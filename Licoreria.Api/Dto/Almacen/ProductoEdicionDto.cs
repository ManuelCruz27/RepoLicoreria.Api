namespace Licoreria.Api.Dto.Almacen
{
    // Datos que carga el formulario de editar producto.
    public class ProductoEdicionDto
    {
        // Solo para mostrarlo: no se edita.
        public string? CodigoBarras { get; set; }
        public string Nombre { get; set; } = "";
        public int MarcaId { get; set; }
        public string Descripcion { get; set; } = "";
        public int ContenidoMl { get; set; }
        public decimal GraduacionAlcohol { get; set; }
        public string Presentacion { get; set; } = "";
        public int CategoriaId { get; set; }
        public decimal PrecioCompra { get; set; }
        public decimal PrecioVenta { get; set; }
        public decimal Iva { get; set; }
        public int? IEPSId { get; set; }

        // Cómo se obtuvo el precio. Null en productos anteriores a 2026-12-23.
        // FormaCosto: CON_IMPUESTOS, SIN_IVA o SIN_IMPUESTOS.
        public decimal? PorcentajeGanancia { get; set; }
        public string? FormaCosto { get; set; }
        public decimal? PrecioCompraCapturado { get; set; }
        public DateTime FechaActualizacion { get; set; }
    }
}
