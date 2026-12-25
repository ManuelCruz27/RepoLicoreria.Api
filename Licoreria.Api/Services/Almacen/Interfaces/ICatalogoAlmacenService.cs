using Licoreria.Api.Dto.Almacen;

namespace Licoreria.Api.Services.Almacen.Interfaces
{
    public interface ICatalogoAlmacenService
    {
        Task<List<CategoriaProductoDto>> ObtenerCategoriasAsync();

        Task<List<MarcaProductoDto>> ObtenerMarcasAsync();

        Task<List<IEPSConsultaDto>> ObtenerIEPSAsync();

        Task<IVASucursalDto?> ObtenerIVAPorSucursalAsync(int sucursalId);
    }
}
