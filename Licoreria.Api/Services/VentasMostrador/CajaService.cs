using Licoreria.Api.Data.VentasDATA;
using Licoreria.Api.Dto.VentasMostradorDto.Caja;
using Licoreria.Api.Entities.VentasMostrador;
using Licoreria.Api.Services.VentasMostrador.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace Licoreria.Api.Services.VentasMostrador
{
    public class CajaService : ICajaService
    {
        // Ids de MST_StatusCajaMostrador. El 2 es PENDIENTE y no se usa: lo que
        // falta por revisar se marca con RequiereRevision.
        private const int ESTATUS_ABIERTA = 1;
        private const int ESTATUS_CERRADA = 3;

        private const int METODO_EFECTIVO = 1;
        private const int VENTA_PAGADA = 1;

        private const int MAX_TEXTO = 255;
        private const int MAX_EQUIPO = 100;

        private readonly LicoreriaVentasDbContext _db;

        public CajaService(LicoreriaVentasDbContext db)
        {
            _db = db;
        }

        //Consultar si el usuario tiene una caja abierta
        public async Task<EstadoCajaDto> ObtenerEstadoAsync(int usuarioId, int sucursalId)
        {
            var estado = await TurnosAbiertos(sucursalId)
                .Where(m => m.UsuarioId == usuarioId)
                .OrderByDescending(m => m.CajaMovimientoId)
                .Select(m => new EstadoCajaDto
                {
                    Abierta = true,
                    CajaMovimientoId = m.CajaMovimientoId,
                    CajaId = m.CajaId,
                    NombreCaja = m.VNT_Gestion_CajasMostrador.Nombre,
                    FechaApertura = m.FechaApertura
                })
                .FirstOrDefaultAsync();

            return estado ?? new EstadoCajaDto { Abierta = false };
        }

        //Cajas activas de la sucursal que nadie tiene abiertas
        public async Task<List<CajaDisponibleDto>> ObtenerDisponiblesAsync(int sucursalId)
        {
            return await _db.VNT_Gestion_CajasMostradors
                .AsNoTracking()
                .Where(c => c.SucursalId == sucursalId && c.Activa)
                .Where(c => !_db.VNT_Gestion_CajasMovimientos
                    .Any(m => m.CajaId == c.CajaId && m.FechaCierre == null))
                .OrderBy(c => c.NumeroCaja)
                .Select(c => new CajaDisponibleDto
                {
                    CajaId = c.CajaId,
                    Nombre = c.Nombre,
                    NumeroCaja = c.NumeroCaja
                })
                .ToListAsync();
        }

        //Abrir caja
        public async Task<EstadoCajaDto> AbrirAsync(
            AbrirCajaDto dto,
            int usuarioId,
            int sucursalId,
            string? ipConexion)
        {
            ValidarMonto(dto.FondoInicial, "El fondo inicial");
            var observaciones = LimpiarTexto(dto.Observaciones, MAX_TEXTO, "Las observaciones");
            var equipo = LimpiarTexto(dto.NombreEquipo, MAX_EQUIPO, "El nombre del equipo");

            // Si algo falla antes del Commit, al salir se revierte.
            await using var tx = await _db.Database.BeginTransactionAsync();

            // Bloquea la caja: dos personas no pueden abrir la misma al mismo tiempo.
            var caja = await _db.VNT_Gestion_CajasMostradors
                .FromSql($"SELECT * FROM VNT_Gestion_CajasMostrador WITH (UPDLOCK, ROWLOCK) WHERE CajaId = {dto.CajaId}")
                .Where(c => c.SucursalId == sucursalId && c.Activa)
                .Select(c => new { c.CajaId, c.Nombre })
                .FirstOrDefaultAsync();

            if (caja == null)
                throw new KeyNotFoundException("La caja no existe o está inactiva en esta sucursal.");

            if (await TurnosAbiertos(sucursalId).AnyAsync(m => m.UsuarioId == usuarioId))
                throw new ReglaCajaException("Ya tienes una caja abierta. Haz el corte antes de abrir otra.");

            if (await TurnosAbiertos(sucursalId).AnyAsync(m => m.CajaId == caja.CajaId))
                throw new ReglaCajaException($"{caja.Nombre} ya está abierta por otro usuario.");

            var turno = new VNT_Gestion_CajasMovimientos
            {
                CajaId = caja.CajaId,
                UsuarioId = usuarioId,
                // Hora local, igual que VentaService: el corte compara ambas fechas.
                FechaApertura = DateTime.Now,
                FondoInicial = dto.FondoInicial,
                // La IP que ve la API puede ser la del módem de la tienda, así que
                // se prefiere la que manda la máquina.
                DireccionIP = IPAddress.TryParse(dto.DireccionIP, out var ip)
                    ? ip.ToString()
                    : ipConexion,
                NombreEquipo = equipo,
                Estatus = ESTATUS_ABIERTA,
                Observaciones = observaciones,
                RequiereRevision = false
            };

            _db.VNT_Gestion_CajasMovimientos.Add(turno);
            await _db.SaveChangesAsync();
            await tx.CommitAsync();

            return new EstadoCajaDto
            {
                Abierta = true,
                CajaMovimientoId = turno.CajaMovimientoId,
                CajaId = caja.CajaId,
                NombreCaja = caja.Nombre,
                FechaApertura = turno.FechaApertura
            };
        }

        //Corte de caja
        public async Task<ResultadoCorteDto> CerrarAsync(
            CerrarCajaDto dto,
            int usuarioId,
            int sucursalId,
            bool esAdmin)
        {
            ValidarMonto(dto.MontoContado, "El monto contado");
            var observaciones = LimpiarTexto(dto.Observaciones, MAX_TEXTO, "Las observaciones");

            await using var tx = await _db.Database.BeginTransactionAsync();

            var abiertos = TurnosAbiertos(sucursalId);

            if (dto.CajaMovimientoId is int movimientoId)
                abiertos = abiertos.Where(m => m.CajaMovimientoId == movimientoId);

            // Solo un ADMIN puede cerrar el turno de otra persona.
            if (dto.CajaMovimientoId == null || !esAdmin)
                abiertos = abiertos.Where(m => m.UsuarioId == usuarioId);

            var turno = await BloquearTurnoAsync(await PrimerIdAsync(abiertos));

            if (turno == null)
                throw new KeyNotFoundException("No se encontró una caja abierta para hacer el corte.");

            var pagos = await PagosEnEfectivo(turno.CajaId, turno.FechaApertura)
                .Select(p => new { p.MontoRecibido, p.Cambio })
                .ToListAsync();

            var esperado = CalculadoraCorte.EfectivoEsperado(
                turno.FondoInicial,
                pagos.Select(p => (p.MontoRecibido, p.Cambio)));

            var ahora = DateTime.Now;

            turno.FechaCierre = ahora;
            turno.MontoEsperado = esperado;
            turno.MontoContado = dto.MontoContado;
            turno.MontoCierre = dto.MontoContado;
            // Negativa = falta dinero; positiva = sobra.
            turno.Diferencia = dto.MontoContado - esperado;
            turno.RequiereRevision = turno.Diferencia != 0;
            turno.Estatus = ESTATUS_CERRADA;

            // Sin observaciones de cierre se conservan las de la apertura.
            if (observaciones != null)
                turno.Observaciones = observaciones;

            await _db.SaveChangesAsync();
            await tx.CommitAsync();

            return new ResultadoCorteDto
            {
                CajaMovimientoId = turno.CajaMovimientoId,
                FechaCierre = ahora,
                MontoContado = dto.MontoContado,
                Mensaje = "Corte de caja registrado correctamente."
            };
        }

        //Consultar cortes por fecha de apertura (ambos días incluidos)
        public async Task<List<CorteConsultaDto>> ObtenerCortesAsync(
            int sucursalId,
            DateTime desde,
            DateTime hasta)
        {
            if (desde.Date > hasta.Date)
                throw new ArgumentException("La fecha inicial no puede ser mayor que la final.");

            var inicio = desde.Date;
            var fin = hasta.Date.AddDays(1);

            // Los turnos abiertos salen siempre: uno olvidado bloquea la caja.
            return await _db.VNT_Gestion_CajasMovimientos
                .AsNoTracking()
                .Where(m => m.VNT_Gestion_CajasMostrador.SucursalId == sucursalId)
                .Where(m => m.FechaCierre == null
                    || (m.FechaApertura >= inicio && m.FechaApertura < fin))
                .OrderByDescending(m => m.FechaApertura)
                .Select(m => new CorteConsultaDto
                {
                    CajaMovimientoId = m.CajaMovimientoId,
                    NombreCaja = m.VNT_Gestion_CajasMostrador.Nombre,
                    Cajero = m.GestionUsuario.Usuario ?? "",
                    FechaApertura = m.FechaApertura,
                    FechaCierre = m.FechaCierre,
                    FondoInicial = m.FondoInicial,
                    MontoEsperado = m.MontoEsperado,
                    MontoContado = m.MontoContado,
                    Diferencia = m.Diferencia,
                    RequiereRevision = m.RequiereRevision,
                    MotivoDiferencia = m.MotivoDiferencia,
                    FechaRevision = m.FechaRevision,
                    Observaciones = m.Observaciones
                })
                .ToListAsync();
        }

        //Marcar como revisado un corte con diferencia
        public async Task RevisarAsync(RevisarCorteDto dto, int usuarioId, int sucursalId)
        {
            var motivo = LimpiarTexto(dto.MotivoDiferencia, MAX_TEXTO, "El motivo")
                ?? throw new ArgumentException("El motivo de la diferencia es obligatorio.");

            var corte = await _db.VNT_Gestion_CajasMovimientos
                .FirstOrDefaultAsync(m =>
                    m.CajaMovimientoId == dto.CajaMovimientoId &&
                    m.VNT_Gestion_CajasMostrador.SucursalId == sucursalId);

            if (corte == null)
                throw new KeyNotFoundException("Corte no encontrado.");

            if (!corte.RequiereRevision)
                throw new ReglaCajaException("Este corte no tiene una diferencia pendiente de revisar.");

            corte.MotivoDiferencia = motivo;
            corte.RevisadoPorUsuarioId = usuarioId;
            corte.FechaRevision = DateTime.Now;
            corte.RequiereRevision = false;

            await _db.SaveChangesAsync();
        }

        public async Task<int> BloquearCajaAbiertaAsync(int usuarioId, int sucursalId)
        {
            var id = await PrimerIdAsync(
                TurnosAbiertos(sucursalId).Where(m => m.UsuarioId == usuarioId));

            var turno = await BloquearTurnoAsync(id);

            return turno?.CajaId ?? throw new CajaNoAbiertaException();
        }

        // ================= Consultas compartidas =================

        private IQueryable<VNT_Gestion_CajasMovimientos> TurnosAbiertos(int sucursalId) =>
            _db.VNT_Gestion_CajasMovimientos
                .AsNoTracking()
                .Where(m => m.FechaCierre == null
                    && m.VNT_Gestion_CajasMostrador.SucursalId == sucursalId);

        private static Task<int?> PrimerIdAsync(IQueryable<VNT_Gestion_CajasMovimientos> turnos) =>
            turnos
                .OrderByDescending(m => m.CajaMovimientoId)
                .Select(m => (int?)m.CajaMovimientoId)
                .FirstOrDefaultAsync();

        // Bloquea el turno por su llave hasta que termine la transacción. Vuelve a
        // revisar que siga abierto, por si alguien lo cerró mientras se esperaba.
        private async Task<VNT_Gestion_CajasMovimientos?> BloquearTurnoAsync(int? id)
        {
            if (id == null)
                return null;

            return await _db.VNT_Gestion_CajasMovimientos
                .FromSql($"SELECT * FROM VNT_Gestion_CajasMovimientos WITH (UPDLOCK, ROWLOCK) WHERE CajaMovimientoId = {id.Value}")
                .Where(m => m.FechaCierre == null)
                .FirstOrDefaultAsync();
        }

        // Una caja solo tiene un turno abierto a la vez, así que todo lo cobrado en
        // ella desde la apertura es de ese turno.
        private IQueryable<VNT_Gestion_VentasPagosDetalles> PagosEnEfectivo(int cajaId, DateTime desde) =>
            _db.VNT_Gestion_VentasPagosDetalles
                .AsNoTracking()
                .Where(p => p.MetodoPagoId == METODO_EFECTIVO
                    && p.VNT_Gestion_Ventas.CajaId == cajaId
                    && p.VNT_Gestion_Ventas.EstatusId == VENTA_PAGADA
                    && p.VNT_Gestion_Ventas.FechaVenta >= desde);

        // ================= Validaciones =================

        private static void ValidarMonto(decimal monto, string campo)
        {
            if (monto < 0)
                throw new ArgumentException($"{campo} no puede ser negativo.");

            if (monto > 9_999_999m)
                throw new ArgumentException($"{campo} es demasiado grande.");

            if (decimal.Round(monto, 2) != monto)
                throw new ArgumentException($"{campo} solo puede tener dos decimales.");
        }

        private static string? LimpiarTexto(string? texto, int maximo, string campo)
        {
            texto = texto?.Trim();

            if (string.IsNullOrEmpty(texto))
                return null;

            if (texto.Length > maximo)
                throw new ArgumentException($"{campo} no puede pasar de {maximo} caracteres.");

            return texto;
        }
    }
}
