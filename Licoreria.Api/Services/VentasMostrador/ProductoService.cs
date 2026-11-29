using Licoreria.Api.Data.AlmacenDATA;
using Licoreria.Api.Dto.VentasMostradorDto;
using Licoreria.Api.Services.VentasMostrador.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Licoreria.Api.Services.VentasMostrador
{
    public class ProductoService : IProductoService
    {
        private readonly LicoreriaAlmacenDbContext _db;

        public ProductoService(LicoreriaAlmacenDbContext db)
        {
            _db = db;
        }

        public async Task<ProductoBusqueda_TicketDto?> BuscarAsync(
            string codigo,
            int sucursalId)
        {
            //limpiar codigo
            codigo = (codigo ?? "").Trim();

            //Validar
            if (string.IsNullOrWhiteSpace(codigo))
            {
                throw new ArgumentException(
                    "Debes mandar el parámetro codigo.");
            }

            if (sucursalId <= 0)
            {
                throw new ArgumentException(
                    "La sucursal no es válida.");
            }

            //Buscar producto

            var producto = await _db.Productos
                .AsNoTracking()
                .Where(p => p.Status == true && (
                    p.CodigoBarras == codigo ||
                    p.SkucodigoInterno == codigo))
                .Select(p => new ProductoBusqueda_TicketDto
                {
                    ProductoId = p.ProductoId,
                    Nombre = p.Nombre,
                    CodigoBarras = p.CodigoBarras,
                    SKUCodigoInterno = p.SkucodigoInterno,
                    Descripcion = p.Descripcion,
                    PrecioVenta = p.PrecioVenta,
                    Existencia = 
                            _db.ALM_InventarioProductos
                            .Where(i => 
                            i.ProductoId == p.ProductoId &&
                            i.SucursalId == sucursalId)
                            .Select(i => (int?)i.StockActual)
                            .FirstOrDefault() ?? 0,
                    SucursalId = sucursalId
                })
                .FirstOrDefaultAsync();

            //validar resultado
            if(producto == null)
            {
                throw new KeyNotFoundException(
                    "No se encontró producto con ese código.");
            }

            // Regresar Dto
            return producto;
        }

    }
}
