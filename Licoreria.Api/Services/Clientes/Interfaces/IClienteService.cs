using Licoreria.Api.Dto.ClienteDto;

namespace Licoreria.Api.Services.Clientes.Interfaces
{
    public interface IClienteService
    {
        Task<ResultadoClienteDto> CrearAsync(CrearClientesDto dto);

        Task<List<ClienteConsultaDto>> ObtenerTodosAsync();

        // Por número devuelve ClienteConsultaDto; por texto, ClienteBusquedaTextoDto.
        Task<IReadOnlyList<ClienteConsultaDto>> BuscarAsync(string q);

        Task<ClienteDetalleDto?> ObtenerPorIdAsync(int id);

        Task<ResultadoClienteDto> EditarAsync(
            int id,
            UpdateClientesDto dto);
    }
}
