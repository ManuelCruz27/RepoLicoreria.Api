using Licoreria.Api.Dto.VentasMostradorDto;

namespace Licoreria.Api.Services.VentasMostrador.Interfaces
{
    public interface IVentaService
    {
        //Cualquier clase que sea un IVentaService debe saber registrar una venta.
        Task<ResultadoVentaDto> RegistrarVentaAsync(
            GestionVentasMostradorDto dto);
    }
}
