namespace Licoreria.Api.Dto.VentasMostradorDto
{
    public class RegistrarPagoDto
    {
        public int MetodoPagoId { get; set; }
        public decimal Monto { get; set; }
        public decimal MontoRecibido { get; set; }
        public decimal Cambio { get; set; }

        // Clave de rastreo o folio. Obligatoria en transferencias.
        public string? Referencia { get; set; }

        // Obligatorios con tarjeta. Nunca se recibe el número completo.
        public string? Autorizacion { get; set; }
        public string? UltimosDigitos { get; set; }
        public string? TipoTerminal { get; set; }   // EXTERNA o CABLE
    }
}
