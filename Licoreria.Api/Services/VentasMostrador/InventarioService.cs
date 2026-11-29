using Licoreria.Api.Data.AlmacenDATA;
using Licoreria.Api.Entities.Almacen.Inventatio;

using Licoreria.Api.Services.VentasMostrador.Interfaces;
using Microsoft.EntityFrameworkCore;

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
                    .FirstOrDefaultAsync(i =>
                        i.ProductoId == productoId &&
                        i.SucursalId == sucursalId);

            if (inventario == null)
            {
                throw new InvalidOperationException(
                    $"No existe inventario para el producto {productoId} " +
                    $"en la sucursal {sucursalId}.");
            }

            // 2. Validar stock
            if (inventario.StockActual < cantidad)
            {
                throw new InvalidOperationException(
                    $"Stock insuficiente para el producto {productoId}. " +
                    $"Disponible: {inventario.StockActual}, " +
                    $"solicitado: {cantidad}.");
            }

            // 3. Descontar
            inventario.StockActual -= cantidad;
            inventario.FechaActualizacion = DateTime.Now;

            // 4. Registrar movimiento
            var movimiento = new ALM_MovimientosInventario
            {
                ProductoId = productoId,
                SucursalId = sucursalId,

                TipoMovimiento = "SALIDA",

                Cantidad = cantidad,

                Referencia = $"VENTA MOSTRADOR #{ventaId}",

                UsuarioID = usuarioId,

                FechaMovimiento = DateTime.Now
            };

            _dbAlmacen.ALM_MovimientosInventarios.Add(movimiento);

            // 5. Guardar
            await _dbAlmacen.SaveChangesAsync();
        }
    }
}