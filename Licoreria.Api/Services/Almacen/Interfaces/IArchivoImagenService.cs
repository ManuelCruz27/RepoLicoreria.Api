namespace Licoreria.Api.Services.Almacen.Interfaces
{
    // Los archivos de las fotos. En la base solo queda su ruta relativa.
    public interface IArchivoImagenService
    {
        // Carpeta donde quedan, para mostrarla al iniciar la API.
        string Carpeta { get; }

        // Revisa que sea una foto, la guarda y devuelve su ruta relativa.
        Task<string> GuardarAsync(IFormFile? archivo, int productoId);

        // Ruta completa, o null si el archivo no está.
        string? Buscar(string? ruta);

        void Borrar(string? ruta);
    }
}
