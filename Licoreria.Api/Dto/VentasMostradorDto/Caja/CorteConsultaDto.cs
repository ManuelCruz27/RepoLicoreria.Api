namespace Licoreria.Api.Dto.VentasMostradorDto.Caja
{
    public class CorteConsultaDto
    {
        public int CajaMovimientoId { get; set; }
        public string NombreCaja { get; set; } = string.Empty;
        public string Cajero { get; set; } = string.Empty;
        public DateTime FechaApertura { get; set; }
        public DateTime? FechaCierre { get; set; }
        public decimal FondoInicial { get; set; }
        public decimal? MontoEsperado { get; set; }
        public decimal? MontoContado { get; set; }
        public decimal? Diferencia { get; set; }
        public bool RequiereRevision { get; set; }
        public string? MotivoDiferencia { get; set; }
        public DateTime? FechaRevision { get; set; }
        public string? Observaciones { get; set; }
    }
}
