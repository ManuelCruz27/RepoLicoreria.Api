using Licoreria.Api.Data.AlmacenDATA;
using Licoreria.Api.Data.VentasDATA;
using Licoreria.Api.Dto;
using Licoreria.Api.Dto.VentasMostradorDto;
using Licoreria.Api.Entities.Almacen;
using Licoreria.Api.Entities.VentasMostrador;
using Licoreria.Api.Services.VentasMostrador.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Licoreria.Api.Controllers.VentasControllers
{
    [Authorize(Roles = "MOSTRADOR,ADMIN")]
    [ApiController]
    [Route("api/[controller]")]
    public class VentasControllers : Controller
    {
        private readonly LicoreriaVentasDbContext _dbVentas;
        private readonly LicoreriaAlmacenDbContext _dbAlmacen;
        private readonly IVentaService _ventaService;
        private readonly IProductoService _productoService;



        public VentasControllers(
            LicoreriaVentasDbContext dbVentas, 
            LicoreriaAlmacenDbContext dbAlmacen, 
            IVentaService ventaService,
            IProductoService productoService)
        {
            _dbVentas = dbVentas;
            _dbAlmacen = dbAlmacen;
            _ventaService = ventaService;
            _productoService = productoService;
        }

        //****************************************************************************************
        //-------------------- Consultar Datos --------------------------------------------------
        //****************************************************************************************

        [HttpGet("BuscarProductoVenta")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> BuscarProductoVenta([FromQuery] string codigo, [FromQuery] int sucursalId)
        {
            try
            {
                var producto =
                    await _productoService.BuscarAsync(
                        codigo,
                        sucursalId);
                return Ok(producto);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    message = "Error API\nError al cargar los datos",
                    detail = ex.Message
                });
            }
        }

        //****************************************************************************************
        //----------------------------- Registrar venta ---------------------------------------
        //****************************************************************************************

        [HttpPost("RegistrarVentaMostrador")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> RegistrarVentaMostrador(
            [FromBody] GestionVentasMostradorDto dto)
        {
            try
            {
                var resultado = 
                    await _ventaService.RegistrarVentaAsync(dto);
                return Ok(resultado);
            }
            catch (Exception ex)
            {
                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    new
                    {
                        mensaje = "Error al registrar la venta",
                        error = ex.Message
                    });
            }

        }



    }
}
