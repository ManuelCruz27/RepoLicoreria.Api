using Licoreria.Api.Dto.LoginDto;

namespace Licoreria.Api.Services.Login.Interfaces
{
    public interface ILoginService
    {
        Task<LoginResponseDto> IniciarSesionAsync(LoginRequestDto dto);

        Task<List<SucursalConsultaDto>> ObtenerSucursalesAsync();
    }
}
