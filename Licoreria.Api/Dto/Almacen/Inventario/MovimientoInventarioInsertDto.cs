namespace Licoreria.Api.Dto.Almacen.Inventario
{
    // El usuario y la sucursal no se reciben: salen del token.
    public class MovimientoInventarioInsertDto
    {
        public int ProductoId { get; set; }

        // ENTRADA, SALIDA o AJUSTE.
        public string TipoMovimiento { get; set; } = "";

        // Piezas que entran o salen. En AJUSTE no se usa.
        public int Cantidad { get; set; }

        // Solo en AJUSTE: las piezas que se contaron. Es la existencia final.
        public int? ExistenciaContada { get; set; }

        public string Referencia { get; set; } = "";

        // La existencia que se veía en pantalla. En AJUSTE debe seguir igual.
        public int StockActual { get; set; }
        public int StockMinimo { get; set; }
    }
}
