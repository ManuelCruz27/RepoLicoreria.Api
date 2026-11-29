namespace Licoreria.Api.Dto.VentasMostradorDto
{
    public class ResultadoVentaDto
    {
        public int VentaId { get; set; }
        public string Mensaje { get; set; } = string.Empty;
        public string FolioTicket { get;  set; }
    }
}
