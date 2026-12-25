using Licoreria.Api.Dto.Almacen.Inventario;

namespace Licoreria.Api.Services.Almacen.Interfaces
{
    // IInventarioService, en VentasMostrador, descuenta existencias al vender.
    // Esta interfaz atiende los movimientos que se capturan en almacén.
    public interface IMovimientoInventarioService
    {
        Task<List<ProductoInventarioDto>> BuscarProductoAsync(string q, int sucursalId);

        Task<ResultadoMovimientoInventarioDto> RegistrarAsync(
            MovimientoInventarioInsertDto dto, int usuarioId, int sucursalId);

        Task<MovimientosConsultaDto> ConsultarAsync(
            DateTime desde, DateTime hasta, string? tipo, string? q, int sucursalId);
    }
}
