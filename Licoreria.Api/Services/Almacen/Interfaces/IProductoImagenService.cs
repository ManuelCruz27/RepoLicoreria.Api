using Licoreria.Api.Dto.Almacen;

namespace Licoreria.Api.Services.Almacen.Interfaces
{
    public interface IProductoImagenService
    {
        // Guarda el archivo y lo registra.
        Task<ResultadoImagenDto> AgregarAsync(ProductoImagenInsertDto dto);

        // Reemplaza el archivo y conserva la posición.
        Task<ResultadoImagenDto> CambiarAsync(int imagenId, CambiarImagenDto dto);

        // Intercambia su posición con la de la principal.
        Task<ResultadoImagenDto> HacerPrincipalAsync(int imagenId);

        // Si era la principal, la siguiente toma su lugar.
        Task<ResultadoImagenDto> EliminarAsync(int imagenId);

        // Ruta completa del archivo.
        Task<string> ObtenerArchivoAsync(int imagenId);

        Task<List<ProductoImagenPrincipalDto>> ObtenerProductosAsync(int sucursalId);

        Task<ProductoDetalleDto> ObtenerDetalleAsync(int productoId, int sucursalId);

        Task<List<ProductoImagenPrincipalDto>> BuscarAsync(string q, int sucursalId);
    }
}
