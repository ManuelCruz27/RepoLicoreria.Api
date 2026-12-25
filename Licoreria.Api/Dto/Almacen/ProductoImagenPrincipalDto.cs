namespace Licoreria.Api.Dto.Almacen
{
    public class ProductoImagenPrincipalDto
    {
        public int ProductoId { get; set; }
        public string Nombre { get; set; } = "";
        public string Descripcion { get; set; } = "";
        public string? CodigoBarras { get; set; }
        public int ContenidoML { get; set; }
        public decimal PrecioVenta { get; set; }

        // Existencias en la sucursal de la sesión.
        public int Existencia { get; set; }

        // Los dos son null si el producto no tiene imagen principal. La foto se pide
        // por ImagenId; Ruta cambia con cada archivo, así que sirve para la caché.
        public int? ImagenId { get; set; }
        public string? Ruta { get; set; }
    }
}
