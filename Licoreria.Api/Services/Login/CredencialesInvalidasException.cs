namespace Licoreria.Api.Services.Login
{
    // El controlador la convierte en 401.
    public class CredencialesInvalidasException : Exception
    {
        public CredencialesInvalidasException(string message) : base(message) { }
    }
}
