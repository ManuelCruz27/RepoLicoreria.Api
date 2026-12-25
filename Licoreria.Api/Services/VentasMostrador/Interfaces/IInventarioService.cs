using Licoreria.Api.Dto.VentasMostradorDto;
using System.Data.Common;

namespace Licoreria.Api.Services.VentasMostrador.Interfaces
{
    public interface IInventarioService
    {
        // Hace que los descuentos formen parte de la transacción de la venta:
        // si la venta se cancela, las existencias regresan.
        Task UsarTransaccionAsync(DbTransaction transaccion);

        // Revisa, sin descontar, que cada producto se pueda vender.
        Task RevisarExistenciasAsync(
            List<ValidarVentaProductoDto> productos,
            int sucursalId);

        Task DescontarInventarioVentaAsync(
        int productoId,
        int sucursalId,
        int cantidad,
        int usuarioId,
        int ventaId);
    }
}
