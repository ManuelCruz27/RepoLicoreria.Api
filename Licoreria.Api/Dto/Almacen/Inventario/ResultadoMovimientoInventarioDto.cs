namespace Licoreria.Api.Dto.Almacen.Inventario
{
    public class ResultadoMovimientoInventarioDto
    {
        public string Message { get; set; } = "";
        public int ProductoId { get; set; }
        public int SucursalId { get; set; }
        public string TipoMovimiento { get; set; } = "";
        public int Cantidad { get; set; }
        public int StockActual { get; set; }
        public int StockMinimo { get; set; }
    }
}
