namespace Licoreria.Api.Dto.VentasMostradorDto
{
    public class ValidarVentaDto
    {
        public List<ValidarVentaProductoDto> Productos { get; set; } = new();
    }

    public class ValidarVentaProductoDto
    {
        public int ProductoId { get; set; }
        public int Cantidad { get; set; }
    }
}
