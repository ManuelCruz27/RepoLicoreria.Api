using Licoreria.Api.Data.AlmacenDATA;
using Licoreria.Api.Data.VentasDATA;
using Licoreria.Api.Dto.VentasMostradorDto;
using Licoreria.Api.Entities.Almacen.Inventatio;
using Licoreria.Api.Entities.VentasMostrador;
using Licoreria.Api.Services.VentasMostrador.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Licoreria.Api.Services.VentasMostrador
{
    public class VentaService : IVentaService
    {
        private readonly LicoreriaVentasDbContext _dbVentas;
        private readonly IInventarioService _inventarioService;
        private readonly ICajaService _cajaService;
        
        private const int CLIENTE_MOSTRADOR_ID = 1;
        private const int METODO_TARJETA_DEBITO = 2;
        private const int METODO_TARJETA_CREDITO = 3;
        private const int METODO_TRANSFERENCIA = 4;
        public VentaService(
        LicoreriaVentasDbContext dbVentas,
        IInventarioService inventarioService,
        ICajaService cajaService)
        {
            _dbVentas = dbVentas;
            _inventarioService = inventarioService;
            _cajaService = cajaService;
        }

        //Revisar antes de cobrar
        public async Task ValidarVentaAsync(
            ValidarVentaDto dto,
            int usuarioId,
            int sucursalId)
        {
            if (dto.Productos == null || dto.Productos.Count == 0)
                throw new ArgumentException("La venta debe contener productos.");

            if (dto.Productos.Any(p => p.Cantidad <= 0))
                throw new ArgumentException("Todas las cantidades deben ser mayores a cero.");

            var caja = await _cajaService.ObtenerEstadoAsync(usuarioId, sucursalId);

            if (!caja.Abierta)
                throw new CajaNoAbiertaException();

            await _inventarioService.RevisarExistenciasAsync(dto.Productos, sucursalId);
        }

        public async Task<ResultadoVentaDto> RegistrarVentaAsync(
            GestionVentasMostradorDto dto)
        {
            // =====================================
            // PASOS 1 - 3
            // Validaciones y cálculos
            // =====================================

            if (dto.Productos == null ||
                dto.Productos.Count == 0)
                throw new ArgumentException(
                    "La venta debe contener productos.");

            if (dto.Pagos == null ||
                dto.Pagos.Count == 0)
                    throw new ArgumentException(
                        "La venta debe contener al menos un método de pago.");

            if (dto.Productos.Any(p => p.Cantidad <= 0))
                throw new ArgumentException("Todas las cantidades deben ser mayores a cero.");

            // El inventario maneja enteros: no permitir 1.5 botellas
            if (dto.Productos.Any(p => p.Cantidad % 1 != 0))
                throw new ArgumentException("Las cantidades deben ser números enteros.");

            // Un producto sin precio saldría gratis si va junto con otros
            var sinPrecio = dto.Productos.FirstOrDefault(p => p.PrecioUnitario <= 0);
            if (sinPrecio != null)
                throw new ArgumentException($"{sinPrecio.Producto} no tiene precio de venta.");

            // El total de la venta debe cuadrar con la suma de las líneas
            var totalLineas = dto.Productos.Sum(p => p.TotalLinea);
            if (totalLineas != dto.Total)
                throw new ArgumentException(
                    $"La suma de los productos ({totalLineas:C2}) " +
                    $"no coincide con el total de la venta ({dto.Total:C2}).");


            var totalPagado = dto.Pagos.Sum(p => p.Monto);
            if (totalPagado != dto.Total)
                throw new ArgumentException(
                    $"El monto pagado ({totalPagado:C2}) " +
                    $"no coincide con el total de la venta ({dto.Total:C2}).");

            if (dto.Pagos.Any(p => p.MontoRecibido < p.Monto))
                throw new ArgumentException("El monto recibido no puede ser menor al monto del pago.");

            ValidarTransferencias(dto.Pagos);
            ValidarTarjetas(dto.Pagos);

            // Reintento de una venta que ya se guardó: se responde la misma, sin repetirla.
            var ventaAnterior = await BuscarVentaRegistradaAsync(dto);
            if (ventaAnterior != null)
                return ventaAnterior;

            // Una sola fecha para toda la venta (venta, pagos y ticket quedan con la misma hora)
            var ahora = DateTime.Now;

            using var tx = 
                await _dbVentas.Database.BeginTransactionAsync();

            try
            {
                // Sin caja abierta no hay venta. El turno queda bloqueado hasta el
                // Commit, para que no se haga el corte mientras se registra.
                int cajaId = await _cajaService.BloquearCajaAbiertaAsync(
                    dto.UsuarioId,
                    dto.SucursalId);

                // Se revisa otra vez con el turno bloqueado: si el mismo ticket llegó dos
                // veces a la vez, la segunda petición esperó aquí a que terminara la primera.
                ventaAnterior = await BuscarVentaRegistradaAsync(dto);
                if (ventaAnterior != null)
                    return ventaAnterior;

                await RevisarReferenciasAsync(dto.Pagos);
                await RevisarAutorizacionesAsync(dto.Pagos, ahora.Date);

                // =====================================
                // PASO 4
                // INSERT VNT_Gestion_Ventas
                // =====================================

                var ventaMostrador = new VNT_Gestion_Ventas
                {
                    SucursalId = dto.SucursalId,
                    UsuarioId = dto.UsuarioId,
                    
                    // Si no viene cliente, se asigna el Cliente Mostrador
                    ClienteId = dto.ClienteId ?? CLIENTE_MOSTRADOR_ID,

                    FechaVenta = ahora,

                    /**
                     * calcular subtotal
                     * Subtotal = Total / 1.16

                        Subtotal = 90.48 / 1.16
                        Subtotal = 78.00

                        calcular el iva
                        IVA = Total - Subtotal

                        IVA = 90.48 - 78.00
                        IVA = 12.48
                     */

                    Subtotal = dto.Subtotal,
                    Descuento = dto.Descuento,
                    IVA = dto.IVA,
                    Total = dto.Total,

                    EstatusId = 1, // PAGADO

                    Observaciones = dto.Observaciones,

                    FechaCreacion = ahora,

                    CajaId = cajaId,

                    ClaveVenta = dto.ClaveVenta

                };

                // Preparar INSERT
                _dbVentas.VNT_Gestion_Ventas.Add(ventaMostrador);

                //ejecutar insert en sql
                await _dbVentas.SaveChangesAsync();

                // En este momento EF ya tiene el VentaId generado
                int ventaId = ventaMostrador.VentaId;

                // =====================================
                // PASO 5
                // INSERT VNT_Gestion_VentasDetalle
                // =====================================
                var detalles = dto.Productos
                  .Select(producto =>
                      new VNT_Gestion_VentasDetalle
                      {
                          VentaId = ventaId,
                          ProductoId = producto.ProductoId,
                          Producto = producto.Producto,
                          Cantidad = producto.Cantidad,
                          PrecioUnitario = producto.PrecioUnitario,
                          PorcentajeDescuento = producto.PorcentajeDescuento,
                          MontoDescuento = producto.MontoDescuento,
                          PorcentajeIVA = producto.PorcentajeIVA,
                          MontoIVA = producto.MontoIVA,
                          Subtotal = producto.Subtotal,
                          TotalLinea = producto.TotalLinea
                      })
                  .ToList();

                    _dbVentas.VNT_Gestion_VentasDetalle
                        .AddRange(detalles);
                await _dbVentas.SaveChangesAsync();

                var prueba = await _dbVentas.VNT_Gestion_VentasDetalle
                .Where(x => x.VentaId == ventaId)
                .ToListAsync();

                if (prueba.Count == 0)
                {
                    throw new Exception(
                        $"EF no encontró detalles para VentaId {ventaId}");
                }
                // =====================================
                // PASO 6
                // Aquí irá VNT_Gestion_VentasPagosDetalles
                // =====================================
                var pagos = dto.Pagos
                    .Select(pago => new VNT_Gestion_VentasPagosDetalles
                    {
                        VentaId = ventaId,
                        MetodoPagoId = pago.MetodoPagoId,

                        Monto = pago.Monto,
                        MontoRecibido = pago.MontoRecibido,
                        Cambio = pago.Cambio,
                        Referencia = pago.Referencia,
                        Autorizacion = pago.Autorizacion,
                        UltimosDigitos = pago.UltimosDigitos,
                        TipoTerminal = pago.TipoTerminal,

                        FechaMovimiento = ahora
                    })
                    .ToList();

                _dbVentas.VNT_Gestion_VentasPagosDetalles
                    .AddRange(pagos);

            
                await _dbVentas.SaveChangesAsync();


                // =====================================
                // PASO 7
                // INSERT VNT_Gestion_Tickets
                // =====================================

                // Buscar la serie activa correspondiente a la sucursal
                var serieTicketId = await _dbVentas.VNT_SerieTicket
                    .Where(s => s.SucursalId == dto.SucursalId && s.Activa)
                    .Select(s => (int?)s.SerieTicketId)
                    .FirstOrDefaultAsync();

                // Incrementar el folio directo en SQL (UPDATE ... SET FolioActual = FolioActual + 1).
                // El UPDATE bloquea la fila hasta el Commit, así dos cajas
                // cobrando al mismo tiempo nunca obtienen el mismo folio.
                // (Requiere EF Core 7 o superior)
                await _dbVentas.VNT_SerieTicket
                    .Where(s => s.SerieTicketId == serieTicketId)
                    .ExecuteUpdateAsync(s =>
                        s.SetProperty(x => x.FolioActual, x => x.FolioActual + 1));

                if (serieTicketId == null)
                    throw new InvalidOperationException(
                        $"No existe una serie de ticket activa para la sucursal {dto.SucursalId}.");

                var serie = await _dbVentas.VNT_SerieTicket
                   .Where(s => s.SerieTicketId == serieTicketId)
                   .Select(s => new { s.Serie, s.FolioActual })
                   .FirstAsync();


                // El folio del ticket es el mismo que queda en la serie
                int nuevoFolio = serie.FolioActual;

                // Las versiones anteriores guardaban el ticket con un número más que la
                // serie. Si el folio ya se usó, se avanza al siguiente libre.
                while (await _dbVentas.VNT_Gestion_Tickets.AnyAsync(t =>
                    t.SerieTicketId == serieTicketId && t.Folio == nuevoFolio))
                {
                    nuevoFolio++;
                }

                if (nuevoFolio != serie.FolioActual)
                    await _dbVentas.VNT_SerieTicket
                        .Where(s => s.SerieTicketId == serieTicketId)
                        .ExecuteUpdateAsync(s =>
                            s.SetProperty(x => x.FolioActual, nuevoFolio));

                // Crear el folio que se mostrará en el ticket
                string folioTicket =
                    $"{serie.Serie}-{nuevoFolio:D6}";

                var ticket = new VNT_Gestion_Tickets
                {
                    VentaId = ventaId,
                    SucursalId = dto.SucursalId,
                    SerieTicketId = serieTicketId.Value,
                    Folio = nuevoFolio,
                    FolioTicket = folioTicket,
                    UsuarioId = dto.UsuarioId,
                    FechaCreacion = ahora,
                    Impresiones = 0,
                    Estatus = true
                };

                _dbVentas.VNT_Gestion_Tickets.Add(ticket);
                await _dbVentas.SaveChangesAsync();

                // =====================================
                // PASO 8 Y 9
                // DESCONTAR INVENTARIO
                // REGISTRAR MOVIMIENTO
                // =====================================

                // Dentro de la misma transacción: si algo falla, no se descuenta nada.
                await _inventarioService.UsarTransaccionAsync(tx.GetDbTransaction());

                // Siempre en el mismo orden, para que dos ventas no se bloqueen entre sí.
                foreach (var producto in dto.Productos.OrderBy(p => p.ProductoId))
                {
                    await _inventarioService.DescontarInventarioVentaAsync(
                        producto.ProductoId,
                        dto.SucursalId,
                        (int)producto.Cantidad,
                        dto.UsuarioId,
                        ventaId);
                }

                // Por ahora terminamos aquí el paso 10
                await tx.CommitAsync();

                return new ResultadoVentaDto
                {
                    VentaId = ventaId,
                    FolioTicket = folioTicket, // agregar la propiedad al DTO si no existe
                    Mensaje = "Venta registrada correctamente"
                };
            }
            catch(DbUpdateException ex)
            {
                await tx.RollbackAsync();

                var errorReal = ex.GetBaseException();
                throw new Exception($"Error SQL al registar la venta: {errorReal.Message}, ex");
            }
            catch
            {
                // Errores de negocio (sin stock, sin serie, etc.) se relanzan tal cual,
                // así el controller puede regresar 400 en lugar de 500
                await tx.RollbackAsync();
                throw;
            }
        }

        // La transferencia es por el total exacto y siempre lleva referencia.
        private static void ValidarTransferencias(List<RegistrarPagoDto> pagos)
        {
            foreach (var pago in pagos)
            {
                if (pago.MetodoPagoId != METODO_TRANSFERENCIA)
                {
                    pago.Referencia = null;
                    continue;
                }

                // Sin espacios ni signos, para reconocer la misma referencia escrita distinto.
                pago.Referencia = new string((pago.Referencia ?? "")
                    .Where(char.IsAsciiLetterOrDigit)
                    .ToArray()).ToUpperInvariant();

                if (pago.Referencia.Length < 6 || pago.Referencia.Length > 50)
                    throw new ArgumentException("La referencia de la transferencia debe tener de 6 a 50 letras o números.");

                if (pago.MontoRecibido != pago.Monto || pago.Cambio != 0)
                    throw new ArgumentException("La transferencia debe ser por el monto exacto, sin cambio.");
            }
        }

        // Un comprobante solo sirve para una venta. El índice único de la base lo
        // asegura si dos cajas usan la misma referencia al mismo tiempo.
        private async Task RevisarReferenciasAsync(List<RegistrarPagoDto> pagos)
        {
            foreach (var referencia in pagos.Where(p => p.Referencia != null).Select(p => p.Referencia))
            {
                var ventaId = await _dbVentas.VNT_Gestion_VentasPagosDetalles
                    .AsNoTracking()
                    .Where(p => p.Referencia == referencia)
                    .Select(p => (int?)p.VentaId)
                    .FirstOrDefaultAsync();

                if (ventaId == null)
                    continue;

                var folio = await _dbVentas.VNT_Gestion_Tickets
                    .AsNoTracking()
                    .Where(t => t.VentaId == ventaId)
                    .Select(t => t.FolioTicket)
                    .FirstOrDefaultAsync();

                throw new ReferenciaRepetidaException(referencia!, folio ?? "sin folio");
            }
        }

        private static bool EsTarjeta(RegistrarPagoDto pago) =>
            pago.MetodoPagoId is METODO_TARJETA_DEBITO or METODO_TARJETA_CREDITO;

        // La tarjeta se cobra en la terminal, por el total exacto.
        private static void ValidarTarjetas(List<RegistrarPagoDto> pagos)
        {
            foreach (var pago in pagos)
            {
                if (!EsTarjeta(pago))
                {
                    pago.Autorizacion = null;
                    pago.UltimosDigitos = null;
                    pago.TipoTerminal = null;
                    continue;
                }

                pago.Autorizacion = (pago.Autorizacion ?? "").Trim().ToUpperInvariant();

                if (pago.Autorizacion.Length is < 4 or > 20 ||
                    !pago.Autorizacion.All(char.IsAsciiLetterOrDigit))
                    throw new ArgumentException("El número de autorización debe tener de 4 a 20 letras o números.");

                if (pago.UltimosDigitos?.Length != 4 || !pago.UltimosDigitos.All(char.IsAsciiDigit))
                    throw new ArgumentException("Se necesitan los últimos 4 dígitos de la tarjeta.");

                if (pago.TipoTerminal is not ("EXTERNA" or "CABLE"))
                    throw new ArgumentException("El tipo de terminal debe ser EXTERNA o CABLE.");

                if (pago.MontoRecibido != pago.Monto || pago.Cambio != 0)
                    throw new ArgumentException("El cobro con tarjeta debe ser por el monto exacto, sin cambio.");
            }
        }

        // Un voucher solo sirve para una venta. Se busca solo en el mismo día, porque
        // los números de autorización se pueden repetir con el tiempo.
        private async Task RevisarAutorizacionesAsync(List<RegistrarPagoDto> pagos, DateTime hoy)
        {
            foreach (var pago in pagos.Where(EsTarjeta))
            {
                var ventaId = await _dbVentas.VNT_Gestion_VentasPagosDetalles
                    .AsNoTracking()
                    .Where(p => p.Autorizacion == pago.Autorizacion
                        && p.UltimosDigitos == pago.UltimosDigitos
                        && p.FechaMovimiento >= hoy)
                    .Select(p => (int?)p.VentaId)
                    .FirstOrDefaultAsync();

                if (ventaId == null)
                    continue;

                var folio = await _dbVentas.VNT_Gestion_Tickets
                    .AsNoTracking()
                    .Where(t => t.VentaId == ventaId)
                    .Select(t => t.FolioTicket)
                    .FirstOrDefaultAsync();

                throw new AutorizacionRepetidaException(pago.Autorizacion!, folio ?? "sin folio");
            }
        }

        // Devuelve la venta que ya se guardó con esta clave, o null si no hay.
        private async Task<ResultadoVentaDto?> BuscarVentaRegistradaAsync(
            GestionVentasMostradorDto dto)
        {
            if (dto.ClaveVenta == null || dto.ClaveVenta == Guid.Empty)
                return null;

            var venta = await _dbVentas.VNT_Gestion_Ventas
                .AsNoTracking()
                .Where(v => v.ClaveVenta == dto.ClaveVenta)
                .Select(v => new { v.VentaId, v.SucursalId, v.Total })
                .FirstOrDefaultAsync();

            if (venta == null)
                return null;

            var folio = await _dbVentas.VNT_Gestion_Tickets
                .AsNoTracking()
                .Where(t => t.VentaId == venta.VentaId)
                .Select(t => t.FolioTicket)
                .FirstOrDefaultAsync() ?? "";

            var guardados = await _dbVentas.VNT_Gestion_VentasDetalle
                .AsNoTracking()
                .Where(d => d.VentaId == venta.VentaId)
                .Select(d => new { d.ProductoId, d.Cantidad })
                .ToListAsync();

            // Si el ticket cambió después de cobrarse, no es un reintento: responder la
            // venta anterior dejaría productos sin cobrar.
            var mismosProductos = guardados
                .Select(d => (d.ProductoId, d.Cantidad))
                .OrderBy(d => d)
                .SequenceEqual(dto.Productos
                    .Select(p => (p.ProductoId, (decimal)p.Cantidad))
                    .OrderBy(p => p));

            if (venta.SucursalId != dto.SucursalId || venta.Total != dto.Total || !mismosProductos)
                throw new VentaDuplicadaException(folio, venta.Total);

            return new ResultadoVentaDto
            {
                VentaId = venta.VentaId,
                FolioTicket = folio,
                Mensaje = "La venta ya estaba registrada"
            };
        }


    }
}
