using Licoreria.Api.Dto;
using Licoreria.Api.Dto.VentasMostradorDto;

namespace Licoreria.Api.Services.VentasMostrador.Interfaces
{
    public interface IProductoService
    {
        Task<ProductoBusqueda_TicketDto?> BuscarAsync(
            string codigo,
            int sucursalId);
    }
}
