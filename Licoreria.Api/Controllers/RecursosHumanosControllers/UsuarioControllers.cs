using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;
using Licoreria.Api.Dto.UsuarioDto;
using Licoreria.Api.Data.RecursosHumanosDATA;
using Licoreria.Api.Services.RecursosHumanos.Interfaces;

namespace Licoreria.Api.Controllers.RecursosHumanosControllers
{
    [Authorize(Roles = "RH,ADMIN")]
    [ApiController]
    [Route("api/[controller]")]
    public class UsuarioControllers : ControllerBase
    {
        private readonly LicoreriaDbContext _db;
        private readonly IUsuarioService _usuarioService;
        public UsuarioControllers(
            LicoreriaDbContext db, 
            IUsuarioService usuarioService)
        {
            _db = db;
            _usuarioService = usuarioService;
        }

        //*****************************************************************
        //-------------- consultar datos ---------------------
        //*****************************************************************

        [HttpGet("ConsultarDatosUsuario")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> ObtenerDatos()
        {
            try
            {
                var usuarios = 
                    await _usuarioService.ObtenerTodosAsync();
                return Ok(usuarios);
            }
            catch (Exception ex)
            {
                return StatusCode(500, 
                    new 
                    { 
                        message = "\tError API \nError al consultar los datos de los usuarios *UsuarioControllers/ConsultarDatosUsuario*",
                        detail = ex.Message
                    });
            }
        }

        //Id
        [HttpGet("BuscarUsuario")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> BuscarUsuario([FromQuery] string q)
        {
            try
            {
                var usuario =
                await _usuarioService.BuscarAsync(q);

                return Ok(usuario);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new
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
                        message = "Error al buscar el usuario.",
                        detail = ex.Message
                    });
            }
            
        }


        [HttpGet("ObtenerPerfiles")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> ObtenerPerfiles()
        {
            try
            {
                var usuario =
                   await _usuarioService.ObtenerPerfilesAsync();
                if (usuario == null)
                {
                    return NotFound(new
                    {
                        message = "Usuario no encontrado."
                    });
                }

                return Ok(usuario);

            }
            catch (Exception ex)
            {

                return StatusCode(500, new
                {
                    message = "Error al consultar el usuario.",
                    detail = ex.Message
                });

            }
        }


        //*****************************************************************
        //-------------------------- Editar ------------------------------
        //*****************************************************************
        
        
        [HttpGet("ObtenerUsuarioDatosPorID/{id:int}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> ObtenerDatosPorID(int id)
        {
          
            try
            {
                var usuario =
                    await _usuarioService.ObtenerPorIdAsync(id);
                if(usuario == null)
                {
                    return NotFound(new
                    {
                        message = "Usuario no encontrado."
                    });
                }

                return Ok(usuario);

            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    message = "Error al consultar el usuario.",
                    detail = ex.Message
                });
            }
        }



        [HttpPut("EditarDatosUsuario/{id:int}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> EditarDatosUsuario(
            [FromRoute]int id,
            [FromBody] UsuarioIUpdateDto dto)
        {
            try
            {
                var usuario = await _usuarioService.EditarAsync(id, dto);
                return Ok(usuario);
            }
            catch(ArgumentException ex)
            {
                return BadRequest(new
                {
                    message = ex.Message,
                });
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new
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
                        message = "Error al actualizar los datos del usuario",
                        detail = ex.Message
                    }); 
            }
            
        }


    }
}
