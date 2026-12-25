using Licoreria.Api.Dto.ClienteDto;
using Licoreria.Api.Services.Clientes;
using Licoreria.Api.Services.Clientes.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Licoreria.Api.Controllers.RecursosHumanosControllers
{
    [Authorize(Roles = "ALMACEN,RH,ADMIN")]
    [ApiController]
    [Route("api/[controller]")]
    public class ClientesControllers : ControllerBase
    {
        private readonly IClienteService _clienteService;

        public ClientesControllers(IClienteService clienteService)
        {
            _clienteService = clienteService;
        }

        [HttpPost("AgregarCliente")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> AgregarCliente([FromBody] CrearClientesDto dto)
        {
            if (dto == null)
                return BadRequest(new { message = "Body requerido." });

            try
            {
                var resultado = await _clienteService.CrearAsync(dto);
                return Created("", resultado);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    message = "Error al crear al cliente",
                    detail = ex.InnerException?.Message ?? ex.Message
                });
            }
        }

        [HttpGet("obtenerClientes")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> OptenerClientes()
        {
            try
            {
                var clientes = await _clienteService.ObtenerTodosAsync();
                return Ok(clientes);
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    message = "Error al obtener a los clientes.",
                    detalle = ex.Message,
                    inner = ex.InnerException?.Message
                });
            }
        }

        [HttpGet("ObtenerDatosPorID/{clienteId:int}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> ObtenerDatosPorID(int clienteId)
        {
            try
            {
                var cliente = await _clienteService.ObtenerPorIdAsync(clienteId);

                // "mesage" (sic): se conserva por WinForms.
                if (cliente == null)
                    return NotFound(new { mesage = "Cliente no encontrado" });

                return Ok(cliente);
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    message = "Error al obtener al cliente.",
                    detalle = ex.Message
                });
            }
        }

        // Sin catch general: un error inesperado sigue saliendo como 500 sin cuerpo propio.
        [HttpPut("EditarDatosCliente/{id:int}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> EditarDatosCliente([FromRoute] int id, [FromBody] UpdateClientesDto dto)
        {
            try
            {
                var resultado = await _clienteService.EditarAsync(id, dto);
                return Ok(resultado);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (ClienteDuplicadoException ex)
            {
                return Conflict(new { message = ex.Message });
            }
        }

        // Busca clientes, no empleados: el nombre se conserva por WinForms.
        [HttpGet("BuscarEmpleado")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> BuscarEmpleado([FromQuery] string q)
        {
            try
            {
                var clientes = await _clienteService.BuscarAsync(q);
                return Ok(clientes);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    message = "Error al obtener al cliente.",
                    detalle = ex.Message,
                    inner = ex.InnerException?.Message
                });
            }
        }
    }
}
