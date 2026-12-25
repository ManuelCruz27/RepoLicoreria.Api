namespace Licoreria.Api.Dto.Almacen.Inventario
{
    public class MovimientosConsultaDto
    {
        // Todos los que cumplen el filtro. Movimientos trae solo los más recientes.
        public int Total { get; set; }
        public List<MovimientoConsultaDto> Movimientos { get; set; } = new();
    }

    public class MovimientoConsultaDto
    {
        public int MovimientoId { get; set; }
        public DateTime Fecha { get; set; }
        public int ProductoId { get; set; }
        public string Producto { get; set; } = "";
        public string? CodigoBarras { get; set; }

        // ENTRADA, SALIDA, AJUSTE o VENTA (en la base es una SALIDA).
        public string Tipo { get; set; } = "";

        // Lo que cambió la existencia: negativo si bajó.
        public int Cambio { get; set; }
        public string Referencia { get; set; } = "";

        // Null si el usuario ya no existe.
        public string? Usuario { get; set; }
    }
}
