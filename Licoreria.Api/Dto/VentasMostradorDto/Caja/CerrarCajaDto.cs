namespace Licoreria.Api.Dto.VentasMostradorDto.Caja
{
    public class CerrarCajaDto
    {
        // Vacío: el turno abierto de quien hace la petición.
        // Con valor: un ADMIN cierra el turno que otra persona dejó abierto.
        public int? CajaMovimientoId { get; set; }
        public decimal MontoContado { get; set; }
        public string? Observaciones { get; set; }
    }
}
