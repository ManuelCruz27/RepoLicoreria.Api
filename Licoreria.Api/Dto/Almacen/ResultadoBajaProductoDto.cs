namespace Licoreria.Api.Dto.Almacen
{
    public class ResultadoBajaProductoDto
    {
        public string Message { get; set; } = "";
        public int ProductoId { get; set; }
        public bool Status { get; set; }
        public int ImagenesEliminadas { get; set; }
    }
}
