using Licoreria.Api.Dto.LoginDto;
using Licoreria.Api.Services.Login;
using Licoreria.Api.Services.Login.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Licoreria.Api.Controllers.LoginControllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly ILoginService _loginService;

        public AuthController(ILoginService loginService)
        {
            _loginService = loginService;
        }

        // Sin catch general: un error inesperado sigue saliendo como 500 sin cuerpo propio.
        [HttpPost("login")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
        public async Task<IActionResult> Login([FromBody] LoginRequestDto dto)
        {
            try
            {
                var resultado = await _loginService.IniciarSesionAsync(dto);
                return Ok(resultado);
            }
            catch (DatosLoginException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (CredencialesInvalidasException ex)
            {
                return Unauthorized(new { message = ex.Message });
            }
            catch (LoginBloqueadoException ex)
            {
                return StatusCode(StatusCodes.Status429TooManyRequests, new { message = ex.Message });
            }
        }

        // "Optener" (sic): el nombre se conserva por WinForms.
        [HttpGet("OptenerSucursales")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> OptenerSucursales()
        {
            try
            {
                var sucursales = await _loginService.ObtenerSucursalesAsync();
                return Ok(sucursales);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error \nError al consultar los datos de las sucursales.", detail = ex.Message });
            }
        }
    }
}
