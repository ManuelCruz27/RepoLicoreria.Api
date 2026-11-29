namespace Licoreria.Api.Dto.VentasMostradorDto
{
    public class RegistrarPagoDto
    {
        public int MetodoPagoId { get; set; }
        public decimal Monto { get; set; }
        public decimal MontoRecibido { get; set; }
        public decimal Cambio { get; set; }
    }
}
