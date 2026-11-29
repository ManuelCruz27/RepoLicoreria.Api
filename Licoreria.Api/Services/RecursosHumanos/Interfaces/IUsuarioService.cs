using Licoreria.Api.Dto.UsuarioDto;
using System.Collections.Generic;

namespace Licoreria.Api.Services.RecursosHumanos.Interfaces
{
    public interface IUsuarioService
    {
        Task<List<UsuarioConsultaDto>> ObtenerTodosAsync();

        Task<List<UsuarioConsultaDto>> BuscarAsync(string q);

        Task<UsuarioConsultaDto> ObtenerPorIdAsync(int id);

        Task<List<UsuarioPerfilesDto?>> ObtenerPerfilesAsync();

        Task<ResultadoUsuarioDto> EditarAsync(
            int id,
            UsuarioIUpdateDto dto);
    }
}
