namespace Licoreria.Api.Services.Login
{
    // El controlador la convierte en 429.
    public class LoginBloqueadoException : Exception
    {
        public LoginBloqueadoException(string message) : base(message) { }
    }
}
