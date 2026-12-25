namespace Licoreria.Api.Dto.VentasMostradorDto.Caja
{
    // El usuario y la sucursal no se reciben: salen del token.
    public class AbrirCajaDto
    {
        public int CajaId { get; set; }
        public decimal FondoInicial { get; set; }
        public string? NombreEquipo { get; set; }
        public string? DireccionIP { get; set; }
        public string? Observaciones { get; set; }
    }
}
