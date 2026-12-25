namespace Licoreria.Api.Dto.Almacen
{
    // Llega como formulario (multipart/form-data), porque trae la foto.
    public class CambiarImagenDto
    {
        public IFormFile? Archivo { get; set; }
    }
}
