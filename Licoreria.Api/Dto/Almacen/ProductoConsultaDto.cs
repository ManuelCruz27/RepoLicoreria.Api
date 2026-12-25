namespace Licoreria.Api.Dto.Almacen
{
    public class ProductoConsultaDto
    {
        public int ProductoId { get; set; }
        public string CodigoBarras { get; set; } = "";
        public string SkucodigoInterno { get; set; } = "";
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
        public bool Status { get; set; }
        public DateTime FechaCreacion { get; set; }
        public DateTime FechaActualizacion { get; set; }
    }
}
