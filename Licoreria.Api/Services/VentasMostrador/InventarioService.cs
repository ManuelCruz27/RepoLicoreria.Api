using Licoreria.Api.Data.AlmacenDATA;
using Licoreria.Api.Dto.VentasMostradorDto;
using Licoreria.Api.Entities.Almacen.Inventatio;

using Licoreria.Api.Services.VentasMostrador.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Data.Common;

namespace Licoreria.Api.Services.Almacen
{
    public class InventarioService : IInventarioService
    {
        private readonly LicoreriaAlmacenDbContext _dbAlmacen;

        public InventarioService(
            LicoreriaAlmacenDbContext dbAlmacen)
        {
            _dbAlmacen = dbAlmacen;
        }

        // Almacén y ventas están en la misma base, así que pueden compartir la conexión.
        public async Task UsarTransaccionAsync(DbTransaction transaccion)
        {
            _dbAlmacen.Database.SetDbConnection(transaccion.Connection);
            await _dbAlmacen.Database.UseTransactionAsync(transaccion);
        }

        public async Task RevisarExistenciasAsync(
            List<ValidarVentaProductoDto> productos,
            int sucursalId)
        {
            foreach (var pedido in productos.GroupBy(p => p.ProductoId))
            {
                var cantidad = pedido.Sum(p => p.Cantidad);

                var producto = await _dbAlmacen.Productos
                    .AsNoTracking()
                    .Where(p => p.ProductoId == pedido.Key && p.Status)
                    .Select(p => new { p.Nombre, p.PrecioVenta })
                    .FirstOrDefaultAsync();

                if (producto == null)
                    throw new KeyNotFoundException(
                        $"El producto {pedido.Key} no existe o está inactivo.");

                if (producto.PrecioVenta <= 0)
                    throw new ArgumentException(
                        $"{producto.Nombre} no tiene precio de venta.");

                var existencia = await _dbAlmacen.ALM_InventarioProductos
                    .AsNoTracking()
                    .Where(i => i.ProductoId == pedido.Key && i.SucursalId == sucursalId)
                    .Select(i => (int?)i.StockActual)
                    .FirstOrDefaultAsync() ?? 0;

                if (existencia < cantidad)
                    throw new StockInsuficienteException(
                        $"No hay existencias suficientes de {producto.Nombre}. " +
                        $"Hay {existencia} y el ticket lleva {cantidad}.",
                        existencia,
                        cantidad);
            }
        }

        public async Task DescontarInventarioVentaAsync(
            int productoId,
            int sucursalId,
            int cantidad,
            int usuarioId,
            int ventaId)
        {
            // 1. Buscar inventario
            var inventario =
                await _dbAlmacen.ALM_InventarioProductos
                    .AsNoTracking()
                    .Where(i =>
                        i.ProductoId == productoId &&
                        i.SucursalId == sucursalId)
                    .Select(i => new { i.InventarioId, i.StockActual })
                    .FirstOrDefaultAsync();

            if (inventario == null)
            {
                throw new InvalidOperationException(
                    $"No existe inventario para el producto {productoId} " +
                    $"en la sucursal {sucursalId}.");
            }

            // 2 y 3. Validar y descontar en una sola instrucción, para no borrar
            // un movimiento de almacén que se guarde al mismo tiempo.
            var ahora = DateTime.Now;

            var descontados = await _dbAlmacen.ALM_InventarioProductos
                .Where(i =>
                    i.InventarioId == inventario.InventarioId &&
                    i.StockActual >= cantidad)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(i => i.StockActual, i => i.StockActual - cantidad)
                    .SetProperty(i => i.FechaActualizacion, ahora));

            if (descontados == 0)
            {
                throw new StockInsuficienteException(
                    $"Stock insuficiente para el producto {productoId}. " +
                    $"Disponible: {inventario.StockActual}, " +
                    $"solicitado: {cantidad}.",
                    inventario.StockActual,
                    cantidad);
            }

            // 4. Registrar movimiento
            var movimiento = new ALM_MovimientosInventario
            {
                ProductoId = productoId,
                SucursalId = sucursalId,

                TipoMovimiento = "SALIDA",

                Cantidad = cantidad,

                Referencia = $"VENTA MOSTRADOR #{ventaId}",

                UsuarioID = usuarioId,

                FechaMovimiento = ahora
            };

            _dbAlmacen.ALM_MovimientosInventarios.Add(movimiento);

            // 5. Guardar
            await _dbAlmacen.SaveChangesAsync();
        }
    }
}