namespace Licoreria.Api.Dto.Almacen
{
    // Llega como formulario (multipart/form-data), porque trae la foto.
    public class ProductoImagenInsertDto
    {
        public int ProductoId { get; set; }

        // De 1 a 4. La 1 es la principal, la que muestra el catálogo.
        public byte Orden { get; set; }
        public IFormFile? Archivo { get; set; }
    }
}
