namespace Licoreria.Api.Services.VentasMostrador.Interfaces
{
    public interface IInventarioService
    {
        Task DescontarInventarioVentaAsync(
        int productoId,
        int sucursalId,
        int cantidad,
        int usuarioId,
        int ventaId);
    }
}
