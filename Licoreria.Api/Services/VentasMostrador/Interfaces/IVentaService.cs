using Licoreria.Api.Dto.VentasMostradorDto;

namespace Licoreria.Api.Services.VentasMostrador.Interfaces
{
    public interface IVentaService
    {
        //Cualquier clase que sea un IVentaService debe saber registrar una venta.
        Task<ResultadoVentaDto> RegistrarVentaAsync(
            GestionVentasMostradorDto dto);

        // Revisa la caja y las existencias antes de pedir el pago. No guarda nada.
        Task ValidarVentaAsync(
            ValidarVentaDto dto,
            int usuarioId,
            int sucursalId);
    }
}
