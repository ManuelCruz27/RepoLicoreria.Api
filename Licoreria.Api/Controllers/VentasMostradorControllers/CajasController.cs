using Licoreria.Api.Dto.VentasMostradorDto.Caja;
using Licoreria.Api.Services.VentasMostrador;
using Licoreria.Api.Services.VentasMostrador.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Licoreria.Api.Controllers.VentasControllers
{
    [Authorize(Roles = "MOSTRADOR,ADMIN")]
    [ApiController]
    [Route("api/[controller]")]
    public class CajasController : ControllerBase
    {
        private readonly ICajaService _cajaService;
        private readonly ILogger<CajasController> _logger;

        public CajasController(
            ICajaService cajaService,
            ILogger<CajasController> logger)
        {
            _cajaService = cajaService;
            _logger = logger;
        }

        [HttpGet("Estado")]
        public Task<IActionResult> Estado() =>
            Ejecutar(async (usuarioId, sucursalId) =>
                await _cajaService.ObtenerEstadoAsync(usuarioId, sucursalId));

        [HttpGet("Disponibles")]
        public Task<IActionResult> Disponibles() =>
            Ejecutar(async (_, sucursalId) =>
                await _cajaService.ObtenerDisponiblesAsync(sucursalId));

        [HttpPost("Abrir")]
        public Task<IActionResult> Abrir([FromBody] AbrirCajaDto dto) =>
            Ejecutar(async (usuarioId, sucursalId) =>
                await _cajaService.AbrirAsync(
                    dto,
                    usuarioId,
                    sucursalId,
                    HttpContext.Connection.RemoteIpAddress?.ToString()));

        // Corte ciego: la respuesta no trae el monto esperado ni la diferencia.
        [HttpPost("Cerrar")]
        public Task<IActionResult> Cerrar([FromBody] CerrarCajaDto dto) =>
            Ejecutar(async (usuarioId, sucursalId) =>
                await _cajaService.CerrarAsync(
                    dto,
                    usuarioId,
                    sucursalId,
                    User.IsInRole("ADMIN")));

        [Authorize(Roles = "ADMIN")]
        [HttpGet("Cortes")]
        public Task<IActionResult> Cortes([FromQuery] DateTime desde, [FromQuery] DateTime hasta) =>
            Ejecutar(async (_, sucursalId) =>
                await _cajaService.ObtenerCortesAsync(sucursalId, desde, hasta));

        [Authorize(Roles = "ADMIN")]
        [HttpPost("Revisar")]
        public Task<IActionResult> Revisar([FromBody] RevisarCorteDto dto) =>
            Ejecutar(async (usuarioId, sucursalId) =>
            {
                await _cajaService.RevisarAsync(dto, usuarioId, sucursalId);
                return new { message = "Corte revisado." };
            });

        // Toma el usuario y la sucursal del token y convierte los errores en respuestas.
        private async Task<IActionResult> Ejecutar(Func<int, int, Task<object>> accion)
        {
            if (!int.TryParse(User.FindFirst("UsuarioId")?.Value, out var usuarioId) ||
                !int.TryParse(User.FindFirst("sucursalId")?.Value, out var sucursalId))
                return Unauthorized(new { message = "La sesión no es válida. Inicia sesión de nuevo." });

            try
            {
                return Ok(await accion(usuarioId, sucursalId));
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (ReglaCajaException ex)
            {
                return Conflict(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en caja. Usuario {UsuarioId}, sucursal {SucursalId}.", usuarioId, sucursalId);
                return StatusCode(500, new { message = "Error al procesar la caja. El detalle está en el registro de la API." });
            }
        }
    }
}
