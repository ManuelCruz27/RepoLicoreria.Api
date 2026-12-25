namespace Licoreria.Api.Dto.VentasMostradorDto.Caja
{
    public class EstadoCajaDto
    {
        public bool Abierta { get; set; }
        public int? CajaMovimientoId { get; set; }
        public int? CajaId { get; set; }
        public string? NombreCaja { get; set; }
        public DateTime? FechaApertura { get; set; }
    }
}
