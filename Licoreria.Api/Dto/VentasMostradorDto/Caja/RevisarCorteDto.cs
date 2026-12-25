namespace Licoreria.Api.Dto.VentasMostradorDto.Caja
{
    public class RevisarCorteDto
    {
        public int CajaMovimientoId { get; set; }
        public string MotivoDiferencia { get; set; } = string.Empty;
    }
}
