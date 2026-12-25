namespace Licoreria.Api.Dto.Almacen.Inventario
{
    public class ProductoInventarioDto
    {
        public int ProductoId { get; set; }
        public string Nombre { get; set; } = "";
        public string? CodigoBarras { get; set; }
        public string? Presentacion { get; set; }
        public int ContenidoML { get; set; }

        // De la sucursal consultada. Null si todavía no tiene existencias registradas.
        public ExistenciasDto? Inventario { get; set; }
    }

    public class ExistenciasDto
    {
        public int StockActual { get; set; }
        public int StockMinimo { get; set; }
    }
}
