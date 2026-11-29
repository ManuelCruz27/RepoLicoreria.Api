namespace Licoreria.Api.Dto.VentasMostradorDto
{
    public class RegistrarVentaDetalleDto
    {
        public int ProductoId { get; set; }

        public string Producto { get; set; } = string.Empty;

        public int Cantidad { get; set; }

        public decimal PrecioUnitario { get; set; }

        public decimal PorcentajeDescuento { get; set; }

        public decimal MontoDescuento { get; set; }

        public decimal PorcentajeIVA { get; set; }

        public decimal MontoIVA { get; set; }

        public decimal Subtotal { get; set; }

        public decimal TotalLinea { get; set; }
    }
}
