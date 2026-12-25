namespace Licoreria.Api.Dto.VentasMostradorDto
{
    public class GestionVentasMostradorDto
    {
        public int VentaId { get; set; }
        public int SucursalId { get; set; }
        public int UsuarioId { get; set; }
        public int? ClienteId { get; set; }
        public DateTime FechaVenta { get; set; }
        public decimal Subtotal { get; set; }
        public decimal Descuento { get; set; }
        public decimal IVA { get; set; }
        public decimal Total { get; set; }
        public int EstatusId { get; set; }
        public string? Observaciones { get; set; }
        public DateTime FechaCreacion { get; set; }
        public int CajaId { get; set; }

        // Identifica el ticket del mostrador. Si llega dos veces, es la misma venta.
        public Guid? ClaveVenta { get; set; }

        public List<RegistrarVentaDetalleDto> Productos { get; set; } = new();
        public List<RegistrarPagoDto> Pagos { get; set; } = new();
    }
}
