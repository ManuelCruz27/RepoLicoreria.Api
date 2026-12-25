using Licoreria.Api.Data.AlmacenDATA;
using Licoreria.Api.Dto.Almacen;
using Licoreria.Api.Entities.Almacen;
using Licoreria.Api.Services.Almacen.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace Licoreria.Api.Services.Almacen
{
    public class ProductoAlmacenService : IProductoAlmacenService
    {
        private static readonly string[] FormasCosto =
            { "CON_IMPUESTOS", "SIN_IVA", "SIN_IMPUESTOS" };

        private readonly LicoreriaAlmacenDbContext _db;

        public ProductoAlmacenService(LicoreriaAlmacenDbContext db)
        {
            _db = db;
        }

        // Mismos campos para el listado, la búsqueda y la consulta por id.
        private static readonly Expression<Func<ALM_Productos, ProductoConsultaDto>> AConsultaDto =
            p => new ProductoConsultaDto
            {
                ProductoId = p.ProductoId,
                CodigoBarras = p.CodigoBarras,
                SkucodigoInterno = p.SkucodigoInterno,
                Nombre = p.Nombre,
                MarcaId = p.MarcaId,
                Descripcion = p.Descripcion,
                ContenidoMl = p.ContenidoMl,
                GraduacionAlcohol = p.GraduacionAlcohol,
                Presentacion = p.Presentacion,
                CategoriaId = p.CategoriaId,
                PrecioCompra = p.PrecioCompra,
                PrecioVenta = p.PrecioVenta,
                Iva = p.Iva,
                IEPSId = p.IEPSId,
                Status = p.Status,
                FechaCreacion = p.FechaCreacion,
                FechaActualizacion = p.FechaActualizacion
            };

        //Crear producto
        public async Task<ResultadoProductoDto> CrearAsync(ProductosInsertDto dto)
        {
            ValidarOrigenPrecio(dto.FormaCosto, dto.PorcentajeGanancia, dto.PrecioCompraCapturado);

            var producto = new ALM_Productos
            {
                CodigoBarras = dto.CodigoBarras,
                SkucodigoInterno = dto.SkucodigoInterno,
                Nombre = dto.Nombre,
                MarcaId = dto.MarcaId,
                Descripcion = dto.Descripcion,
                ContenidoMl = dto.ContenidoML,
                GraduacionAlcohol = dto.GraduacionAlcohol,
                Presentacion = dto.Presentacion,
                CategoriaId = dto.CategoriaId,
                PrecioCompra = dto.PrecioCompra,
                PrecioVenta = dto.PrecioVenta,
                Iva = dto.IVA,
                IEPSId = await ValidarIEPSAsync(dto.IEPSId),
                PorcentajeGanancia = dto.PorcentajeGanancia,
                FormaCosto = dto.FormaCosto,
                PrecioCompraCapturado = dto.PrecioCompraCapturado,
                FechaCreacion = DateTime.UtcNow,
                FechaActualizacion = DateTime.UtcNow,
                Status = true
            };

            _db.Productos.Add(producto);
            await _db.SaveChangesAsync();

            return new ResultadoProductoDto
            {
                Message = "Producto creado correctamente",
                ProductoId = producto.ProductoId
            };
        }

        //Consultar los productos activos
        public async Task<List<ProductoConsultaDto>> ObtenerActivosAsync()
        {
            return await _db.Productos
                .AsNoTracking()
                .Where(p => p.Status)
                .OrderBy(p => p.ProductoId)
                .Select(AConsultaDto)
                .ToListAsync();
        }

        //Consultar un producto, activo o no
        public async Task<ProductoConsultaDto?> ObtenerPorIdAsync(int productoId)
        {
            return await _db.Productos
                .AsNoTracking()
                .Where(p => p.ProductoId == productoId)
                .Select(AConsultaDto)
                .FirstOrDefaultAsync();
        }

        //Cargar datos en formulario de editar por id
        public async Task<ProductoEdicionDto?> ObtenerParaEditarAsync(int productoId)
        {
            return await _db.Productos
                .AsNoTracking()
                .Where(p => p.ProductoId == productoId)
                .Select(p => new ProductoEdicionDto
                {
                    CodigoBarras = p.CodigoBarras,
                    Nombre = p.Nombre,
                    MarcaId = p.MarcaId,
                    Descripcion = p.Descripcion,
                    ContenidoMl = p.ContenidoMl,
                    GraduacionAlcohol = p.GraduacionAlcohol,
                    Presentacion = p.Presentacion,
                    CategoriaId = p.CategoriaId,
                    PrecioCompra = p.PrecioCompra,
                    PrecioVenta = p.PrecioVenta,
                    Iva = p.Iva,
                    IEPSId = p.IEPSId,
                    PorcentajeGanancia = p.PorcentajeGanancia,
                    FormaCosto = p.FormaCosto,
                    PrecioCompraCapturado = p.PrecioCompraCapturado,
                    FechaActualizacion = p.FechaActualizacion
                })
                .FirstOrDefaultAsync();
        }

        //Buscar productos activos por id, código de barras, SKU o nombre
        public async Task<List<ProductoConsultaDto>> BuscarAsync(string q, string tipo)
        {
            q = (q ?? "").Trim();
            tipo = (tipo ?? "").Trim().ToLower();

            if (string.IsNullOrWhiteSpace(q))
                throw new ArgumentException("Debes mandar parámetro q.");

            if (string.IsNullOrWhiteSpace(tipo))
                throw new ArgumentException("Debes mandar un tipo de busqueda");

            var query = _db.Productos
                .AsNoTracking()
                .Where(p => p.Status);

            switch (tipo)
            {
                case "productoid":
                    if (!int.TryParse(q, out var productoId))
                        throw new ArgumentException("El ProductoId debe ser numérico.");

                    query = query.Where(p => p.ProductoId == productoId);
                    break;

                case "codigobarras":
                    query = query.Where(p => p.CodigoBarras == q);
                    break;

                case "skucodigo":
                    query = query.Where(p => p.SkucodigoInterno == q);
                    break;

                case "nombre":
                    query = query.Where(p => p.Nombre.Contains(q));
                    break;

                default:
                    throw new ArgumentException("Tipo de búsqueda no válida.");
            }

            return await query
                .Select(AConsultaDto)
                .ToListAsync();
        }

        //Editar producto
        public async Task<ResultadoProductoDto> EditarAsync(
            int productoId, ProductosUpDateDto dto)
        {
            var producto = await _db.Productos
                .FirstOrDefaultAsync(p => p.ProductoId == productoId);

            if (producto == null)
                throw new KeyNotFoundException("Producto no encontrado.");

            ValidarOrigenPrecio(dto.FormaCosto, dto.PorcentajeGanancia, dto.PrecioCompraCapturado);

            producto.IEPSId = await ValidarIEPSAsync(dto.IEPSId, producto.IEPSId);

            // Si cambió el costo y no se indica cómo se capturó, lo anterior ya no
            // corresponde y queda vacío.
            if (dto.FormaCosto != null || dto.PrecioCompra != producto.PrecioCompra)
            {
                producto.PorcentajeGanancia = dto.PorcentajeGanancia;
                producto.FormaCosto = dto.FormaCosto;
                producto.PrecioCompraCapturado = dto.PrecioCompraCapturado;
            }

            producto.Nombre = dto.Nombre;
            producto.MarcaId = dto.MarcaId;
            producto.Descripcion = dto.Descripcion;
            producto.ContenidoMl = dto.ContenidoML;
            producto.GraduacionAlcohol = dto.GraduacionAlcohol;
            producto.Presentacion = dto.Presentacion;
            producto.CategoriaId = dto.CategoriaId;
            producto.PrecioCompra = dto.PrecioCompra;
            producto.PrecioVenta = dto.PrecioVenta;
            producto.Iva = dto.IVA;
            producto.FechaActualizacion = DateTime.UtcNow;

            await _db.SaveChangesAsync();

            return new ResultadoProductoDto
            {
                Message = "Producto actualizado correctamente",
                ProductoId = producto.ProductoId
            };
        }

        //Baja lógica: cambia el status y borra las imágenes del producto
        public async Task<ResultadoBajaProductoDto> CambiarStatusAsync(
            int productoId, UpdateStatusDto dto)
        {
            var producto = await _db.Productos
                .FirstOrDefaultAsync(p => p.ProductoId == productoId);

            if (producto == null)
                throw new KeyNotFoundException("Producto no encontrado.");

            var imagenes = await _db.ProductoImagenes
                .Where(i => i.ProductoId == productoId)
                .ToListAsync();

            producto.Status = dto.Status;
            producto.FechaActualizacion = DateTime.Now;

            _db.ProductoImagenes.RemoveRange(imagenes);

            await _db.SaveChangesAsync();

            return new ResultadoBajaProductoDto
            {
                Message = "Producto actualizado (baja lógica) e imágenes eliminadas.",
                ProductoId = productoId,
                Status = producto.Status,
                ImagenesEliminadas = imagenes.Count
            };
        }

        // Los tres datos van juntos: o se mandan todos o ninguno.
        private static void ValidarOrigenPrecio(
            string? formaCosto, decimal? porcentajeGanancia, decimal? precioCapturado)
        {
            if (formaCosto == null && porcentajeGanancia == null && precioCapturado == null)
                return;

            if (!FormasCosto.Contains(formaCosto))
                throw new ArgumentException("La forma del costo debe ser CON_IMPUESTOS, SIN_IVA o SIN_IMPUESTOS.");

            if (porcentajeGanancia is not (>= 0 and < 1000))
                throw new ArgumentException("El porcentaje de ganancia no es válido.");

            if (precioCapturado is not > 0)
                throw new ArgumentException("El precio de compra capturado debe ser mayor a cero.");
        }

        // Null o 0 significan "sin IEPS". Al editar se acepta el IEPS que el
        // producto ya tenía, aunque después se haya dado de baja.
        private async Task<int?> ValidarIEPSAsync(int? iepsId, int? iepsActual = null)
        {
            if (iepsId == null || iepsId == 0)
                return null;

            if (iepsId == iepsActual)
                return iepsId;

            var existe = await _db.IEPS
                .AnyAsync(i => i.IEPSId == iepsId && i.Status);

            if (!existe)
                throw new ArgumentException("El IEPS seleccionado no existe o está inactivo.");

            return iepsId;
        }
    }
}
