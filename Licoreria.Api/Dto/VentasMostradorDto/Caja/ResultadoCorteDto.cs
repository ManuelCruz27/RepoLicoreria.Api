namespace Licoreria.Api.Dto.VentasMostradorDto.Caja
{
    // Corte ciego: aquí no van el monto esperado ni la diferencia.
    // Solo se ven en CorteConsultaDto, que es para ADMIN.
    public class ResultadoCorteDto
    {
        public int CajaMovimientoId { get; set; }
        public DateTime FechaCierre { get; set; }
        public decimal MontoContado { get; set; }
        public string Mensaje { get; set; } = string.Empty;
    }
}
