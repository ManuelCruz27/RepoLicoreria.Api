using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text;
using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Licoreria.Api.Dto.EmpleadoDto;
using Licoreria.Api.Entities.RecursosHumanos.EmpleadoEntities;
using Licoreria.Api.Entities.RecursosHumanos.UsuarioEntities;
using Licoreria.Api.Data.RecursosHumanosDATA;
using Licoreria.Api.Services.RecursosHumanos.Interfaces;


namespace Licoreria.Api.Controllers.RecursosHumanosControllers
{
    [Authorize(Roles = "RH,ADMIN")]
    [ApiController]
    [Route("api/[controller]")]
    public class EmpleadosController : ControllerBase
    {
        private readonly IEmpleadoService _empleadoService;

        public EmpleadosController(
            IEmpleadoService empleadoService)
        {
            _empleadoService = empleadoService;
        }

        //****************************************************************************************
        //----------------------------- Agregar Empleados ---------------------------------------
        //****************************************************************************************

        [HttpPost("AgregarEmpleados")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> Crear([FromBody] EmpleadoCreateDto dto)
        {
            try
            {
                var resultado = await _empleadoService.CrearAsync(dto);
                return StatusCode(
                    StatusCodes.Status201Created,
                    resultado);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new
                {
                    message = ex.Message,
                });
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(new
                {
                    message = ex.Message,
                });
            }
            catch (Exception ex) 
            {
                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    new
                    {
                        message = "Error al crear empleado/usuario",
                        detail = ex.Message
                    });
            }

        }

        //****************************************************************************************
        //-------------------- Consultar Datos --------------------------------------------------
        //****************************************************************************************

        //API para consultar informacion de los empleados
        [HttpGet("ConsultarDatosEmpleados")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> ObtenerTodos()
        {
            try
            {
               var empleados = 
                    await _empleadoService.ObtenerTodosAsync();
                return Ok(empleados);
            }
            catch (Exception ex)
            {
                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    new 
                    { 
                        message = "\tError API \nError al consultar los datos de los empleado/ConsultarDatosEmpleados", 
                        detail = ex.Message
                    });
            }
        }


        [HttpGet("BuscarEmpleado")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> Buscar(
            [FromQuery] string q)
        {
            try
            {
                var buscar =
                    await _empleadoService.BuscarAsync(q);
                return Ok(buscar);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new
                {
                    message = ex.Message
                });
            }
            catch (Exception ex)
            {
                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    new
                    {
                        message = "Error al buscar empleado.",
                        detail = ex.Message
                    });
            }

        }

        //****************************************************************************************
        //------------------ Editar empleados ----------------------
        //****************************************************************************************

        //Cargar datos del cliente por id en formulario EditarEmpleados
        [HttpGet("ObtenerDatosPorId/{id:int}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> ObtenerDatosPorId(int id)
        {
            try
            {
                var empleado = await _empleadoService.ObtenerPorIdAsync(id);
                if (empleado == null)
                {
                    return NotFound(new
                    {
                        message = "Empleado no encontrado."
                    });
                }

                return Ok(empleado);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    message = "Error al consultar el empleado.",
                    detail = ex.Message
                });
            }
        }


        [HttpPut("EditarDatosPorId/{id:int}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> EditarDatosPorId(
            [FromRoute] int id, 
            [FromBody] EmpleadoUpdateDto dto)
        {
            try
            {
                var empleado =
                    await _empleadoService.EditarAsync(id, dto);
                return Ok(empleado);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new
                {
                    message = ex.Message
                });
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new
                {
                    message = ex.Message
                });
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(new
                {
                    message = ex.Message
                });
            }
            catch (Exception ex) 
            {
                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    new
                    {
                        message = "Error al actualizar los datos del empleado.",
                        detail = ex.Message
                    });
            }

        }


        //****************************************************************************************
    }
}
