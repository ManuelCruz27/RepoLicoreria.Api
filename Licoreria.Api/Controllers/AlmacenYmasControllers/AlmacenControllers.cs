using Licoreria.Api.Dto.Almacen;
using Licoreria.Api.Dto.Almacen.Inventario;
using Licoreria.Api.Services.Almacen;
using Licoreria.Api.Services.Almacen.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Licoreria.Api.Controllers.AlmacenYmasControllers
{
    [Authorize(Roles = "ALMACEN,ADMIN")]
    [ApiController]
    [Route("api/[controller]")]
    public class AlmacenControllers : ControllerBase
    {
        private readonly IProductoAlmacenService _productoService;
        private readonly ICatalogoAlmacenService _catalogoService;
        private readonly IMovimientoInventarioService _movimientoService;
        private readonly IProductoImagenService _imagenService;

        public AlmacenControllers(
            IProductoAlmacenService productoService,
            ICatalogoAlmacenService catalogoService,
            IMovimientoInventarioService movimientoService,
            IProductoImagenService imagenService)
        {
            _productoService = productoService;
            _catalogoService = catalogoService;
            _movimientoService = movimientoService;
            _imagenService = imagenService;
        }

        //************************ Productos ******************************************

        [HttpPost("AgregarProducto")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> AgregarProducto([FromBody] ProductosInsertDto dto)
        {
            if (dto == null)
                return BadRequest(new { message = "Body requerido." });

            try
            {
                var resultado = await _productoService.CrearAsync(dto);
                return Created("", resultado);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    message = "Error al crear producto",
                    detail = ex.InnerException?.Message ?? ex.Message
                });
            }
        }

        [HttpGet("VerProductos")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> VerProductos()
        {
            try
            {
                var productos = await _productoService.ObtenerActivosAsync();
                return Ok(productos);
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    mensaje = "Error al obtener productos",
                    detalle = ex.Message
                });
            }
        }

        [HttpGet("ObtenerDatosPorId/{id:int}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> ObtenerDatosPorId(int id)
        {
            try
            {
                var producto = await _productoService.ObtenerPorIdAsync(id);
                return Ok(producto);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    message = "Error Api \nError al consultar los datos de los AlmacenDto/CargarCategoriasProductos",
                    detail = ex.Message
                });
            }
        }

        // Sin catch general: un error inesperado sigue saliendo como 500 sin cuerpo propio.
        [HttpGet("BuscarProducto")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> BuscarProducto([FromQuery] string q, [FromQuery] string tipo)
        {
            try
            {
                var productos = await _productoService.BuscarAsync(q, tipo);
                return Ok(productos);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpGet("EditarProducto/{productoId:int}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> EditarProducto(int productoId)
        {
            try
            {
                var producto = await _productoService.ObtenerParaEditarAsync(productoId);
                return Ok(producto);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    message = "Error API \nError al consultar los datos de los AlmacenDto/CargarCategoriasProductos",
                    detail = ex.Message
                });
            }
        }

        [HttpPut("EditarProducto/{productoId:int}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> EditarProducto([FromRoute] int productoId, [FromBody] ProductosUpDateDto dto)
        {
            try
            {
                var resultado = await _productoService.EditarAsync(productoId, dto);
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
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    mensaje = "Error al obtener productos",
                    detalle = ex.Message
                });
            }
        }

        [HttpPost("Eliminar/{productoId:int}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> EliminarProducto(int productoId, [FromBody] UpdateStatusDto dto)
        {
            try
            {
                var resultado = await _productoService.CambiarStatusAsync(productoId, dto);
                return Ok(resultado);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    message = "Error API.\n Error al eliminar el producto y sus imágenes.",
                    detail = ex.Message
                });
            }
        }

        //************************ Catálogos ******************************************

        [HttpGet("CargarCategoriasProductos")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> CargarCategoriasProductos()
        {
            try
            {
                var categorias = await _catalogoService.ObtenerCategoriasAsync();
                return Ok(categorias);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    message = "Error API \nError al consultar los datos de los AlmacenDto/CargarCategoriasProductos",
                    detail = ex.Message
                });
            }
        }

        [HttpGet("CargarMarcaProductos")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> CargarMarcaProductos()
        {
            try
            {
                var marcas = await _catalogoService.ObtenerMarcasAsync();
                return Ok(marcas);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    message = "Error API \nError al consultar los datos de los AlmacenDto/CargarMarcaProductos",
                    detail = ex.Message
                });
            }
        }

        [HttpGet("CargarIEPS")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> CargarIEPS()
        {
            try
            {
                var ieps = await _catalogoService.ObtenerIEPSAsync();
                return Ok(ieps);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    message = "Error API\nError al consultar los IEPS.",
                    detail = ex.Message
                });
            }
        }

        [HttpGet("CargarIVA/{SucursalId:int}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> CargarIVA(int SucursalId)
        {
            try
            {
                var iva = await _catalogoService.ObtenerIVAPorSucursalAsync(SucursalId);

                if (iva == null)
                    return NotFound(new { message = "Sucursal o IVA no encontrado." });

                return Ok(iva);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    message = "Error API\nError al consultar el IVA de la sucursal.",
                    detail = ex.Message
                });
            }
        }

        //************************ Inventario *****************************************

        [HttpGet("CargarDatos")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> CargarDatos([FromQuery] string q)
        {
            try
            {
                var productos = await _movimientoService.BuscarProductoAsync(q, SucursalDeLaSesion());
                return Ok(productos);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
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

        [HttpPost("MovimientoInventario")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> MovimientoInventario([FromBody] MovimientoInventarioInsertDto dto)
        {
            if (dto == null)
                return BadRequest(new { message = "Body requerido." });

            try
            {
                var resultado = await _movimientoService.RegistrarAsync(
                    dto, UsuarioDeLaSesion(), SucursalDeLaSesion());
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
            catch (StockInsuficienteException ex)
            {
                return BadRequest(new
                {
                    message = ex.Message,
                    stockActual = ex.StockActual,
                    cantidadSolicitada = ex.CantidadSolicitada
                });
            }
            catch (ExistenciaModificadaException ex)
            {
                return Conflict(new { message = ex.Message, stockActual = ex.StockActual });
            }
            catch (AjusteNegativoException ex)
            {
                return BadRequest(new
                {
                    message = ex.Message,
                    stockActual = ex.StockActual,
                    ajuste = ex.Ajuste
                });
            }
            catch (DbUpdateException ex)
            {
                return StatusCode(500, new
                {
                    message = "Error al guardar en base de datos.",
                    detail = ex.InnerException?.Message ?? ex.Message
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    message = "Error general en API.",
                    detail = ex.Message
                });
            }
        }

        [HttpGet("VerMovimientos")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> VerMovimientos(
            [FromQuery] DateTime desde,
            [FromQuery] DateTime hasta,
            [FromQuery] string? tipo,
            [FromQuery] string? q)
        {
            try
            {
                return Ok(await _movimientoService.ConsultarAsync(
                    desde, hasta, tipo, q, SucursalDeLaSesion()));
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    message = "Error al consultar los movimientos.",
                    detail = ex.Message
                });
            }
        }

        //************************ Imágenes *******************************************

        // Las existencias que se muestran son las de la sucursal del token.
        private int SucursalDeLaSesion() =>
            int.TryParse(User.FindFirst("sucursalId")?.Value, out var sucursalId) ? sucursalId : 0;

        private int UsuarioDeLaSesion() =>
            int.TryParse(User.FindFirst("UsuarioId")?.Value, out var usuarioId) ? usuarioId : 0;

        // La foto llega y se guarda en la computadora donde corre la API.
        [HttpPost("AgregarImagen")]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(ArchivoImagenService.TamanoMaximo + 64 * 1024)]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public Task<IActionResult> AgregarImagen([FromForm] ProductoImagenInsertDto dto) =>
            EditarImagen(() => _imagenService.AgregarAsync(dto));

        [HttpPut("CambiarImagen/{imagenId:int}")]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(ArchivoImagenService.TamanoMaximo + 64 * 1024)]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public Task<IActionResult> CambiarImagen(int imagenId, [FromForm] CambiarImagenDto dto) =>
            EditarImagen(() => _imagenService.CambiarAsync(imagenId, dto));

        [HttpGet("Imagen/{imagenId:int}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> Imagen(int imagenId)
        {
            try
            {
                var archivo = await _imagenService.ObtenerArchivoAsync(imagenId);

                return PhysicalFile(archivo,
                    Path.GetExtension(archivo).Equals(".png", StringComparison.OrdinalIgnoreCase)
                        ? "image/png"
                        : "image/jpeg");
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    message = "Error al cargar la foto.",
                    detail = ex.Message
                });
            }
        }

        [HttpPut("HacerPrincipal/{imagenId:int}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public Task<IActionResult> HacerPrincipal(int imagenId) =>
            EditarImagen(() => _imagenService.HacerPrincipalAsync(imagenId));

        [HttpDelete("EliminarImagen/{imagenId:int}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public Task<IActionResult> EliminarImagen(int imagenId) =>
            EditarImagen(() => _imagenService.EliminarAsync(imagenId));

        // Agregar y las tres ediciones responden igual.
        private async Task<IActionResult> EditarImagen(Func<Task<ResultadoImagenDto>> accion)
        {
            try
            {
                return Ok(await accion());
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    message = "Error al editar la imagen",
                    detail = ex.InnerException?.Message ?? ex.Message
                });
            }
        }

        [HttpGet("ProductosConImagenPrincipal")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> ProductosConImagenPrincipal()
        {
            try
            {
                var productos = await _imagenService.ObtenerProductosAsync(SucursalDeLaSesion());
                return Ok(productos);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    message = "Error API\nError al cargar los datos.",
                    detail = ex.Message
                });
            }
        }

        [HttpGet("ProductoDetalleImagenes/{productoId:int}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> ProductoDetalleImagenes(int productoId)
        {
            try
            {
                var producto = await _imagenService.ObtenerDetalleAsync(productoId, SucursalDeLaSesion());
                return Ok(producto);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    message = "Error API al obtener el detalle del producto.",
                    detail = ex.Message
                });
            }
        }

        [HttpGet("BuscarImagenProducto")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> BuscarImagenProducto([FromQuery] string q)
        {
            try
            {
                var productos = await _imagenService.BuscarAsync(q, SucursalDeLaSesion());
                return Ok(productos);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    message = "Error API\nError al cargar los datos.",
                    detail = ex.Message
                });
            }
        }
    }
}
