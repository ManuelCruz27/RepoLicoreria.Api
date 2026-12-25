using Licoreria.Api.Dto.Almacen;

namespace Licoreria.Api.Services.Almacen.Interfaces
{
    // IProductoService, en VentasMostrador, busca productos para el ticket.
    // Esta interfaz administra el catálogo de productos.
    public interface IProductoAlmacenService
    {
        Task<ResultadoProductoDto> CrearAsync(ProductosInsertDto dto);

        Task<List<ProductoConsultaDto>> ObtenerActivosAsync();

        Task<ProductoConsultaDto?> ObtenerPorIdAsync(int productoId);

        Task<ProductoEdicionDto?> ObtenerParaEditarAsync(int productoId);

        Task<List<ProductoConsultaDto>> BuscarAsync(string q, string tipo);

        Task<ResultadoProductoDto> EditarAsync(
            int productoId,
            ProductosUpDateDto dto);

        Task<ResultadoBajaProductoDto> CambiarStatusAsync(
            int productoId,
            UpdateStatusDto dto);
    }
}
