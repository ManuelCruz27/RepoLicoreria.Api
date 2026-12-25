namespace Licoreria.Api.Services.Clientes
{
    // Tipo propio para responder 409 solo por un correo repetido: EF Core también
    // lanza InvalidOperationException cuando falla la conexión, y eso es un 500.
    public class ClienteDuplicadoException : InvalidOperationException
    {
        public ClienteDuplicadoException(string message) : base(message) { }
    }
}
