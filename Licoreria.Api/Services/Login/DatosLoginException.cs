namespace Licoreria.Api.Services.Login
{
    // Tipo propio para responder 400 solo por datos faltantes o inválidos: una clave JWT mal
    // configurada también lanza ArgumentException, y eso es un 500.
    public class DatosLoginException : ArgumentException
    {
        public DatosLoginException(string message) : base(message) { }
    }
}
