using Licoreria.Api.Dto.VentasMostradorDto.Caja;

namespace Licoreria.Api.Services.VentasMostrador.Interfaces
{
    public interface ICajaService
    {
        Task<EstadoCajaDto> ObtenerEstadoAsync(int usuarioId, int sucursalId);

        Task<List<CajaDisponibleDto>> ObtenerDisponiblesAsync(int sucursalId);

        Task<EstadoCajaDto> AbrirAsync(
            AbrirCajaDto dto,
            int usuarioId,
            int sucursalId,
            string? ipConexion);

        Task<ResultadoCorteDto> CerrarAsync(
            CerrarCajaDto dto,
            int usuarioId,
            int sucursalId,
            bool esAdmin);

        Task<List<CorteConsultaDto>> ObtenerCortesAsync(
            int sucursalId,
            DateTime desde,
            DateTime hasta);

        Task RevisarAsync(RevisarCorteDto dto, int usuarioId, int sucursalId);

        // Para registrar una venta. Se llama dentro de la transacción de la venta:
        // deja bloqueado el turno para que no se haga el corte a la mitad.
        Task<int> BloquearCajaAbiertaAsync(int usuarioId, int sucursalId);
    }
}
