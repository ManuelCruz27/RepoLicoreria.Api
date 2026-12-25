namespace Licoreria.Api.Services.Login.Interfaces
{
    public interface IControlIntentosLogin
    {
        // Cuenta un intento. Devuelve false si la clave ya está bloqueada.
        bool RegistrarIntento(string clave);

        // Borra los intentos después de un inicio de sesión correcto.
        void Reiniciar(string clave);
    }
}
