using Licoreria.Api.Services.Almacen.Interfaces;

namespace Licoreria.Api.Services.Almacen
{
    // Guarda las fotos en el disco de la computadora donde corre la API.
    // La carpeta se indica en Imagenes:Carpeta (en Linux, la variable de entorno
    // Imagenes__Carpeta) y debe estar fuera de la carpeta donde se publica la API.
    public class ArchivoImagenService : IArchivoImagenService
    {
        public const long TamanoMaximo = 8 * 1024 * 1024;

        private readonly ILogger<ArchivoImagenService> _logger;
        private readonly string? _carpeta;

        public ArchivoImagenService(
            IConfiguration configuration,
            IWebHostEnvironment entorno,
            ILogger<ArchivoImagenService> logger)
        {
            _logger = logger;

            var configurada = configuration["Imagenes:Carpeta"]?.Trim();

            if (!string.IsNullOrEmpty(configurada))
                _carpeta = Path.GetFullPath(configurada, entorno.ContentRootPath);
        }

        public string Carpeta => _carpeta
            ?? throw new InvalidOperationException("Falta configurar Imagenes:Carpeta, donde se guardan las fotos.");

        public async Task<string> GuardarAsync(IFormFile? archivo, int productoId)
        {
            if (archivo == null || archivo.Length == 0)
                throw new ArgumentException("Falta la foto.");

            if (archivo.Length > TamanoMaximo)
                throw new ArgumentException("La foto es demasiado grande. El máximo es de 8 MB.");

            await using var origen = archivo.OpenReadStream();

            // El tipo sale del contenido: el nombre que manda el cliente no se usa.
            var inicio = new byte[8];
            var leidos = await origen.ReadAtLeastAsync(inicio, inicio.Length, throwOnEndOfStream: false);
            var extension = ExtensionDe(inicio.AsSpan(0, leidos))
                ?? throw new ArgumentException("El archivo no es una foto JPG o PNG.");

            var ruta = $"imagenes/productos/{productoId}/{Guid.NewGuid()}{extension}";
            var destino = Path.Combine(Carpeta, ruta);

            Directory.CreateDirectory(Path.GetDirectoryName(destino)!);

            try
            {
                await using var copia = new FileStream(destino, FileMode.CreateNew, FileAccess.Write);
                await copia.WriteAsync(inicio.AsMemory(0, leidos));
                await origen.CopyToAsync(copia);
            }
            catch
            {
                Borrar(ruta);
                throw;
            }

            return ruta;
        }

        public string? Buscar(string? ruta)
        {
            var completa = RutaCompleta(ruta);
            return completa != null && File.Exists(completa) ? completa : null;
        }

        // Si no se puede borrar, solo queda un archivo sin usar.
        public void Borrar(string? ruta)
        {
            var completa = RutaCompleta(ruta);

            if (completa == null)
                return;

            try
            {
                File.Delete(completa);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _logger.LogWarning(ex, "No se pudo borrar la foto {Ruta}", ruta);
            }
        }

        // Las rutas anteriores las escribía el cliente: no se sale de la carpeta.
        private string? RutaCompleta(string? ruta)
        {
            if (string.IsNullOrWhiteSpace(ruta))
                return null;

            var raiz = Path.GetFullPath(Path.Combine(Carpeta, "imagenes")) + Path.DirectorySeparatorChar;
            var completa = Path.GetFullPath(Path.Combine(Carpeta, ruta.Trim().Replace('\\', '/')));

            return completa.StartsWith(raiz, StringComparison.Ordinal) ? completa : null;
        }

        private static string? ExtensionDe(ReadOnlySpan<byte> inicio)
        {
            if (inicio.StartsWith(new byte[] { 0xFF, 0xD8, 0xFF }))
                return ".jpg";

            return inicio.StartsWith(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A })
                ? ".png"
                : null;
        }
    }
}
