using Licoreria.Api.Data.AlmacenDATA;
using Licoreria.Api.Dto.Almacen.Inventario;
using Licoreria.Api.Entities.Almacen;
using Licoreria.Api.Entities.Almacen.Inventatio;
using Licoreria.Api.Entities.RecursosHumanos.UsuarioEntities;
using Licoreria.Api.Services.Almacen.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Text.RegularExpressions;

namespace Licoreria.Api.Services.Almacen
{
    public class MovimientoInventarioService : IMovimientoInventarioService
    {
        private const int MaximoMovimientos = 500;

        // Así empieza la referencia que escribe InventarioService al vender.
        private const string ReferenciaVenta = "VENTA MOSTRADOR #";

        private readonly LicoreriaAlmacenDbContext _db;

        public MovimientoInventarioService(LicoreriaAlmacenDbContext db)
        {
            _db = db;
        }

        //Buscar por código de barras; si no hay, por SKU y al final por id
        public async Task<List<ProductoInventarioDto>> BuscarProductoAsync(string q, int sucursalId)
        {
            q = (q ?? "").Trim();

            if (string.IsNullOrWhiteSpace(q))
                throw new ArgumentException("Debes mandar un parámetro q.");

            var activos = _db.Productos
                .AsNoTracking()
                .Where(p => p.Status);

            var productos = await ConExistencias(
                activos.Where(p => p.CodigoBarras == q), sucursalId).ToListAsync();

            if (productos.Count == 0)
            {
                productos = await ConExistencias(
                    activos.Where(p => p.SkucodigoInterno == q), sucursalId).ToListAsync();
            }

            if (productos.Count == 0 && int.TryParse(q, out var productoId))
            {
                productos = await ConExistencias(
                    activos.Where(p => p.ProductoId == productoId), sucursalId).ToListAsync();
            }

            if (productos.Count == 0)
                throw new KeyNotFoundException("No se encontraron productos con ese criterio");

            return productos;
        }

        //Registrar entrada, salida o ajuste
        public async Task<ResultadoMovimientoInventarioDto> RegistrarAsync(
            MovimientoInventarioInsertDto dto, int usuarioId, int sucursalId)
        {
            if (usuarioId <= 0 || sucursalId <= 0)
                throw new ArgumentException("La sesión no tiene usuario o sucursal. Inicia sesión otra vez.");

            if (dto.ProductoId <= 0)
                throw new ArgumentException("ProductoId inválido.");

            var tipoMovimiento = (dto.TipoMovimiento ?? "").Trim().ToUpperInvariant();

            if (tipoMovimiento != "ENTRADA" && tipoMovimiento != "SALIDA" && tipoMovimiento != "AJUSTE")
                throw new ArgumentException("TipoMovimiento inválido. Usa ENTRADA, SALIDA o AJUSTE.");

            if (tipoMovimiento == "AJUSTE")
            {
                if (dto.ExistenciaContada == null)
                    throw new ArgumentException("En un ajuste, indica las piezas que se contaron.");

                if (dto.ExistenciaContada < 0)
                    throw new AjusteNegativoException(
                        "Las piezas contadas no pueden ser negativas.",
                        dto.StockActual,
                        dto.ExistenciaContada.Value);
            }
            else if (dto.Cantidad <= 0)
            {
                throw new ArgumentException("La cantidad debe ser mayor a 0.");
            }

            if (dto.StockMinimo < 0)
                throw new ArgumentException("La existencia mínima no puede ser negativa.");

            var referencia = (dto.Referencia ?? "").Trim();

            if (referencia.Length == 0 || referencia.Length > 60)
                throw new ArgumentException("El motivo es requerido, de hasta 60 letras.");

            var existeProducto = await _db.Productos
                .AnyAsync(p => p.ProductoId == dto.ProductoId && p.Status);

            if (!existeProducto)
                throw new KeyNotFoundException("Producto no encontrado o inactivo.");

            // Si algo falla antes del Commit, al salir se revierte.
            await using var transaction = await _db.Database.BeginTransactionAsync();

            var inventarioId = await _db.ALM_InventarioProductos
                .AsNoTracking()
                .Where(i =>
                    i.ProductoId == dto.ProductoId &&
                    i.SucursalId == sucursalId)
                .Select(i => (int?)i.InventarioId)
                .FirstOrDefaultAsync();

            // Bloquea el registro hasta el Commit, para que una venta al mismo
            // tiempo no cambie las existencias con las que se hace la cuenta.
            var inventario = inventarioId == null
                ? null
                : await _db.ALM_InventarioProductos
                    .FromSql($"SELECT * FROM ALM_InventarioProductos WITH (UPDLOCK, ROWLOCK) WHERE InventarioId = {inventarioId.Value}")
                    .FirstOrDefaultAsync();

            if (inventario == null)
            {
                inventario = new ALM_InventarioProductos
                {
                    ProductoId = dto.ProductoId,
                    SucursalId = sucursalId,
                    StockActual = 0
                };

                _db.ALM_InventarioProductos.Add(inventario);
            }

            var anterior = inventario.StockActual;
            var nuevoStock = CalcularStock(tipoMovimiento, anterior, dto);
            var cantidad = Math.Abs(nuevoStock - anterior);

            // Hora local, igual que los movimientos de las ventas.
            var ahora = DateTime.Now;

            // La cantidad siempre es positiva: en un ajuste, la referencia dice
            // de cuánto a cuánto cambió. Un conteo que coincide no es un movimiento.
            if (cantidad > 0)
            {
                _db.ALM_MovimientosInventarios.Add(new ALM_MovimientosInventario
                {
                    ProductoId = dto.ProductoId,
                    SucursalId = sucursalId,
                    TipoMovimiento = tipoMovimiento,
                    Cantidad = cantidad,
                    Referencia = tipoMovimiento == "AJUSTE"
                        ? $"{referencia} (DE {anterior} A {nuevoStock})"
                        : referencia,
                    UsuarioID = usuarioId,
                    FechaMovimiento = ahora
                });
            }

            inventario.StockActual = nuevoStock;
            inventario.StockMinimo = dto.StockMinimo;
            inventario.FechaActualizacion = ahora;

            await _db.SaveChangesAsync();
            await transaction.CommitAsync();

            return new ResultadoMovimientoInventarioDto
            {
                Message = "Movimiento de inventario registrado correctamente.",
                ProductoId = inventario.ProductoId,
                SucursalId = inventario.SucursalId,
                TipoMovimiento = tipoMovimiento,
                Cantidad = cantidad,
                StockActual = inventario.StockActual,
                StockMinimo = inventario.StockMinimo
            };
        }

        //Consultar los movimientos de la sucursal, del más reciente al más antiguo
        public async Task<MovimientosConsultaDto> ConsultarAsync(
            DateTime desde, DateTime hasta, string? tipo, string? q, int sucursalId)
        {
            if (sucursalId <= 0)
                throw new ArgumentException("La sesión no tiene sucursal. Inicia sesión otra vez.");

            // Se incluye completo el último día.
            var inicio = desde.Date;
            var fin = hasta.Date.AddDays(1);

            if (inicio >= fin)
                throw new ArgumentException("La fecha inicial no puede ser mayor que la final.");

            var consulta = _db.ALM_MovimientosInventarios
                .AsNoTracking()
                .Where(m =>
                    m.SucursalId == sucursalId &&
                    m.FechaMovimiento >= inicio &&
                    m.FechaMovimiento < fin);

            tipo = (tipo ?? "").Trim().ToUpperInvariant();

            consulta = tipo switch
            {
                "" => consulta,
                "ENTRADA" or "AJUSTE" => consulta.Where(m => m.TipoMovimiento == tipo),
                "VENTA" => consulta.Where(m => m.Referencia.StartsWith(ReferenciaVenta)),
                "SALIDA" => consulta.Where(m =>
                    m.TipoMovimiento == tipo &&
                    (m.Referencia == null || !m.Referencia.StartsWith(ReferenciaVenta))),
                _ => throw new ArgumentException("Tipo inválido. Usa ENTRADA, SALIDA, VENTA o AJUSTE.")
            };

            q = (q ?? "").Trim();

            // Incluye los productos dados de baja: su historial sigue contando.
            if (q.Length > 0)
            {
                int.TryParse(q, out var productoId);

                consulta = consulta.Where(m =>
                    m.ProductoId == productoId ||
                    m.Productos.CodigoBarras == q ||
                    m.Productos.SkucodigoInterno == q ||
                    m.Productos.Nombre.Contains(q));
            }

            var total = await consulta.CountAsync();

            // El usuario va aparte para no perder movimientos si ya no existe.
            var filas = await consulta
                .OrderByDescending(m => m.MovimientoId)
                .Take(MaximoMovimientos)
                .Select(m => new
                {
                    m.MovimientoId,
                    m.FechaMovimiento,
                    m.ProductoId,
                    m.Productos.Nombre,
                    m.Productos.CodigoBarras,
                    m.TipoMovimiento,
                    m.Cantidad,
                    m.Referencia,
                    Usuario = _db.Set<RH_GestionUsuario>()
                        .Where(u => u.UsuarioId == m.UsuarioID)
                        .Select(u => u.Usuario)
                        .FirstOrDefault()
                })
                .ToListAsync();

            return new MovimientosConsultaDto
            {
                Total = total,
                Movimientos = filas.Select(m => new MovimientoConsultaDto
                {
                    MovimientoId = m.MovimientoId,
                    Fecha = m.FechaMovimiento,
                    ProductoId = m.ProductoId,
                    Producto = m.Nombre,
                    CodigoBarras = m.CodigoBarras,
                    Tipo = (m.Referencia ?? "").StartsWith(ReferenciaVenta) ? "VENTA" : m.TipoMovimiento,
                    Cambio = CalcularCambio(m.TipoMovimiento, m.Cantidad, m.Referencia ?? ""),
                    Referencia = m.Referencia ?? "",
                    Usuario = m.Usuario
                }).ToList()
            };
        }

        private static int CalcularCambio(string tipoMovimiento, int cantidad, string referencia)
        {
            if (tipoMovimiento == "SALIDA")
                return -cantidad;

            // El ajuste guarda la diferencia sin signo; la referencia termina en "(DE 10 A 4)".
            // Los anteriores a 2026-12-23 no lo traen y siempre sumaban.
            var conteo = Regex.Match(referencia, @"\(DE (-?\d+) A (-?\d+)\)$");

            return tipoMovimiento == "AJUSTE" && conteo.Success
                ? int.Parse(conteo.Groups[2].Value) - int.Parse(conteo.Groups[1].Value)
                : cantidad;
        }

        private static int CalcularStock(
            string tipoMovimiento, int stockActual, MovimientoInventarioInsertDto dto)
        {
            if (tipoMovimiento == "ENTRADA")
                return checked(stockActual + dto.Cantidad);

            if (tipoMovimiento == "SALIDA")
            {
                if (stockActual < dto.Cantidad)
                    throw new StockInsuficienteException(
                        $"No hay existencias suficientes: hay {stockActual} y se quieren sacar {dto.Cantidad}.",
                        stockActual,
                        dto.Cantidad);

                return stockActual - dto.Cantidad;
            }

            // AJUSTE: si se vendió algo mientras se contaba, el conteo ya no sirve.
            if (stockActual != dto.StockActual)
                throw new ExistenciaModificadaException(
                    $"La existencia cambió de {dto.StockActual} a {stockActual} mientras contabas. " +
                    "Revisa el conteo y captúralo otra vez.",
                    stockActual);

            return dto.ExistenciaContada!.Value;
        }

        private IQueryable<ProductoInventarioDto> ConExistencias(
            IQueryable<ALM_Productos> productos, int sucursalId)
        {
            return productos.Select(p => new ProductoInventarioDto
            {
                ProductoId = p.ProductoId,
                Nombre = p.Nombre,
                CodigoBarras = p.CodigoBarras,
                Presentacion = p.Presentacion,
                ContenidoML = p.ContenidoMl,
                Inventario = _db.ALM_InventarioProductos
                    .Where(i => i.ProductoId == p.ProductoId && i.SucursalId == sucursalId)
                    .Select(i => new ExistenciasDto
                    {
                        StockActual = i.StockActual,
                        StockMinimo = i.StockMinimo
                    })
                    .FirstOrDefault()
            });
        }
    }
}
