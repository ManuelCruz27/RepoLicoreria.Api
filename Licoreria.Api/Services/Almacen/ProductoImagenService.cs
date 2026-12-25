using Licoreria.Api.Data.AlmacenDATA;
using Licoreria.Api.Dto.Almacen;
using Licoreria.Api.Entities.Almacen;
using Licoreria.Api.Services.Almacen.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Licoreria.Api.Services.Almacen
{
    public class ProductoImagenService : IProductoImagenService
    {
        // Posición de la imagen que muestra el catálogo.
        private const byte PRINCIPAL = 1;
        private const byte MAXIMO = 4;

        private readonly LicoreriaAlmacenDbContext _db;
        private readonly IArchivoImagenService _archivos;

        public ProductoImagenService(
            LicoreriaAlmacenDbContext db, IArchivoImagenService archivos)
        {
            _db = db;
            _archivos = archivos;
        }

        //Guardar y registrar una imagen
        public async Task<ResultadoImagenDto> AgregarAsync(ProductoImagenInsertDto dto)
        {
            if (dto.Orden < PRINCIPAL || dto.Orden > MAXIMO)
                throw new ArgumentException($"La posición debe ser de {PRINCIPAL} a {MAXIMO}.");

            if (!await ProductosActivos().AnyAsync(p => p.ProductoId == dto.ProductoId))
                throw new KeyNotFoundException("Producto no encontrado o inactivo.");

            if (await _db.ProductoImagenes.AnyAsync(i =>
                    i.ProductoId == dto.ProductoId && i.Orden == dto.Orden))
                throw new ArgumentException("El producto ya tiene una foto en esa posición.");

            var ruta = await _archivos.GuardarAsync(dto.Archivo, dto.ProductoId);

            var imagen = new ALM_ProductoImagenes
            {
                ProductoId = dto.ProductoId,
                Ruta = ruta,
                Orden = dto.Orden,
                EsPrincipal = dto.Orden == PRINCIPAL,
                FechaCreacion = DateTime.UtcNow
            };

            _db.ProductoImagenes.Add(imagen);
            await GuardarOBorrarAsync(ruta);

            return Resultado("Imagen registrada", imagen.ImagenId);
        }

        //Reemplazar el archivo de una imagen
        public async Task<ResultadoImagenDto> CambiarAsync(int imagenId, CambiarImagenDto dto)
        {
            var imagen = await ObtenerImagenAsync(imagenId);
            var anterior = imagen.Ruta;

            imagen.Ruta = await _archivos.GuardarAsync(dto.Archivo, imagen.ProductoId);
            await GuardarOBorrarAsync(imagen.Ruta);
            _archivos.Borrar(anterior);

            return Resultado("Imagen cambiada", imagenId);
        }

        // Si no se pudo registrar, el archivo nuevo no se queda.
        private async Task GuardarOBorrarAsync(string ruta)
        {
            try
            {
                await _db.SaveChangesAsync();
            }
            catch
            {
                _archivos.Borrar(ruta);
                throw;
            }
        }

        //Obtener el archivo de una imagen
        public async Task<string> ObtenerArchivoAsync(int imagenId)
        {
            var imagen = await ObtenerImagenAsync(imagenId);

            return _archivos.Buscar(imagen.Ruta)
                ?? throw new KeyNotFoundException("El archivo de la foto no está en el servidor.");
        }

        //Poner una imagen como principal
        public async Task<ResultadoImagenDto> HacerPrincipalAsync(int imagenId)
        {
            var imagen = await ObtenerImagenAsync(imagenId);

            if (!imagen.EsPrincipal || imagen.Orden != PRINCIPAL)
            {
                byte primero = PRINCIPAL;
                byte anterior = imagen.Orden;

                // En una sola instrucción: la base no acepta dos imágenes del mismo
                // producto en la misma posición, ni por un momento.
                await _db.ProductoImagenes
                    .Where(i => i.ProductoId == imagen.ProductoId &&
                        (i.ImagenId == imagenId || i.EsPrincipal || i.Orden == primero))
                    .ExecuteUpdateAsync(s => s
                        .SetProperty(i => i.Orden, i =>
                            i.ImagenId == imagenId ? primero
                            : i.Orden == primero ? anterior
                            : i.Orden)
                        .SetProperty(i => i.EsPrincipal, i => i.ImagenId == imagenId));
            }

            return Resultado("Imagen principal actualizada", imagenId);
        }

        //Eliminar imagen
        public async Task<ResultadoImagenDto> EliminarAsync(int imagenId)
        {
            var imagen = await ObtenerImagenAsync(imagenId);

            // Si algo falla antes del Commit, al salir se revierte.
            await using var tx = await _db.Database.BeginTransactionAsync();

            _db.ProductoImagenes.Remove(imagen);
            await _db.SaveChangesAsync();

            if (imagen.EsPrincipal)
            {
                var siguiente = await _db.ProductoImagenes
                    .Where(i => i.ProductoId == imagen.ProductoId)
                    .OrderBy(i => i.Orden)
                    .FirstOrDefaultAsync();

                if (siguiente != null)
                {
                    // Es la de menor posición, así que la 1 está libre o ya es suya.
                    siguiente.Orden = PRINCIPAL;
                    siguiente.EsPrincipal = true;
                    await _db.SaveChangesAsync();
                }
            }

            await tx.CommitAsync();
            _archivos.Borrar(imagen.Ruta);

            return Resultado("Imagen eliminada", imagenId);
        }

        private async Task<ALM_ProductoImagenes> ObtenerImagenAsync(int imagenId) =>
            await _db.ProductoImagenes.FirstOrDefaultAsync(i => i.ImagenId == imagenId)
                ?? throw new KeyNotFoundException("La imagen ya no existe.");

        private static ResultadoImagenDto Resultado(string mensaje, int imagenId) =>
            new() { Message = mensaje, ImagenId = imagenId };

        //Consultar los productos activos con su imagen principal
        public async Task<List<ProductoImagenPrincipalDto>> ObtenerProductosAsync(int sucursalId)
        {
            return await ConImagenPrincipal(
                    ProductosActivos().OrderBy(p => p.Nombre).ThenBy(p => p.ProductoId), sucursalId)
                .ToListAsync();
        }

        //Consultar un producto activo con sus existencias e imágenes
        public async Task<ProductoDetalleDto> ObtenerDetalleAsync(int productoId, int sucursalId)
        {
            var producto = await ProductosActivos()
                .Where(p => p.ProductoId == productoId)
                .Select(p => new ProductoDetalleDto
                {
                    ProductoId = p.ProductoId,
                    Nombre = p.Nombre,
                    CodigoBarras = p.CodigoBarras,
                    SKUCodigoInterno = p.SkucodigoInterno,
                    Descripcion = p.Descripcion,
                    ContenidoML = p.ContenidoMl,
                    GraduacionAlcohol = p.GraduacionAlcohol,
                    Presentacion = p.Presentacion,
                    PrecioVenta = p.PrecioVenta,
                    FechaActualizacion = p.FechaActualizacion,
                    Marca = _db.MarcaProductos
                        .Where(m => m.MarcaId == p.MarcaId)
                        .Select(m => m.Marca)
                        .FirstOrDefault(),
                    Categoria = _db.CategoriasProductos
                        .Where(c => c.CategoriaId == p.CategoriaId)
                        .Select(c => c.Nombre)
                        .FirstOrDefault()
                })
                .FirstOrDefaultAsync();

            if (producto == null)
                throw new KeyNotFoundException("Producto no encontrado o inactivo.");

            // Sin registro en esta sucursal, quedan en 0.
            var inventario = await _db.ALM_InventarioProductos
                .AsNoTracking()
                .Where(i => i.ProductoId == productoId && i.SucursalId == sucursalId)
                .Select(i => new { i.StockActual, i.StockMinimo })
                .FirstOrDefaultAsync();

            producto.StockActual = inventario?.StockActual ?? 0;
            producto.StockMinimo = inventario?.StockMinimo ?? 0;

            producto.Imagenes = await _db.ProductoImagenes
                .AsNoTracking()
                .Where(i => i.ProductoId == productoId)
                .OrderBy(i => i.Orden)
                .Select(i => new ProductoImagenDto
                {
                    ImagenId = i.ImagenId,
                    Ruta = i.Ruta,
                    Orden = i.Orden,
                    EsPrincipal = i.EsPrincipal
                })
                .ToListAsync();

            return producto;
        }

        //Buscar por código de barras y, si no hay, por id
        public async Task<List<ProductoImagenPrincipalDto>> BuscarAsync(string q, int sucursalId)
        {
            q = (q ?? "").Trim();

            if (string.IsNullOrWhiteSpace(q))
                throw new ArgumentException("Debes mandar un parámetro q.");

            var productos = await ConImagenPrincipal(
                    ProductosActivos().Where(p => p.CodigoBarras == q), sucursalId)
                .ToListAsync();

            if (productos.Count == 0 && int.TryParse(q, out var productoId))
            {
                productos = await ConImagenPrincipal(
                        ProductosActivos().Where(p => p.ProductoId == productoId), sucursalId)
                    .ToListAsync();
            }

            if (productos.Count == 0)
                throw new KeyNotFoundException("No se encontraron productos con ese criterio.");

            return productos;
        }

        private IQueryable<ALM_Productos> ProductosActivos()
        {
            return _db.Productos
                .AsNoTracking()
                .Where(p => p.Status);
        }

        private IQueryable<ProductoImagenPrincipalDto> ConImagenPrincipal(
            IQueryable<ALM_Productos> productos,
            int sucursalId)
        {
            return productos.Select(p => new ProductoImagenPrincipalDto
            {
                ProductoId = p.ProductoId,
                Nombre = p.Nombre,
                Descripcion = p.Descripcion,
                CodigoBarras = p.CodigoBarras,
                ContenidoML = p.ContenidoMl,
                PrecioVenta = p.PrecioVenta,
                Existencia = _db.ALM_InventarioProductos
                    .Where(i => i.ProductoId == p.ProductoId && i.SucursalId == sucursalId)
                    .Select(i => (int?)i.StockActual)
                    .FirstOrDefault() ?? 0,
                ImagenId = _db.ProductoImagenes
                    .Where(i => i.ProductoId == p.ProductoId && i.EsPrincipal)
                    .Select(i => (int?)i.ImagenId)
                    .FirstOrDefault(),
                Ruta = _db.ProductoImagenes
                    .Where(i => i.ProductoId == p.ProductoId && i.EsPrincipal)
                    .Select(i => i.Ruta)
                    .FirstOrDefault()
            });
        }
    }
}
