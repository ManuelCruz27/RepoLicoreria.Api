using Licoreria.Api.Dto.EmpleadoDto;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace Licoreria.Api.Services.RecursosHumanos.Interfaces
{
    public interface IEmpleadoService
    {
        //Recibo los datos del empleado y devuelvo el resultado de haberlo creado.
        Task<ResultadoEmpleadoDto> CrearAsync(
            EmpleadoCreateDto dto);
        Task<List<EmpleadoConsultaDto>> ObtenerTodosAsync();
        
        Task<List<EmpleadoConsultaDto>> BuscarAsync(string q);

        Task<EmpleadoConsultaDto?> ObtenerPorIdAsync(int id);

        Task<ResultadoEmpleadoDto> EditarAsync(
            int id,
            EmpleadoUpdateDto dto);

        

    }
}
