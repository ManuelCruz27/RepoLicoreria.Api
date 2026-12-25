using Licoreria.Api.Services.Login.Interfaces;
using Microsoft.Extensions.Caching.Memory;

namespace Licoreria.Api.Services.Login
{
    // Se registra como Singleton: el conteo vive en la memoria de la API y se comparte
    // entre peticiones. Se pierde al reiniciarla y no se comparte entre varios servidores.
    public class ControlIntentosLogin : IControlIntentosLogin
    {
        public const int MaximoIntentos = 5;
        public const int MinutosBloqueo = 5;

        private readonly IMemoryCache _cache;
        private readonly object _candado = new();

        public ControlIntentosLogin(IMemoryCache cache)
        {
            _cache = cache;
        }

        public bool RegistrarIntento(string clave)
        {
            // El intento se cuenta antes de verificar la contraseña, para que
            // varias peticiones simultáneas no pasen del límite.
            lock (_candado)
            {
                var intentos = _cache.TryGetValue(Llave(clave), out int previos) ? previos : 0;

                // Bloqueado: no se renueva el tiempo, para que termine a los 5 minutos.
                if (intentos >= MaximoIntentos)
                    return false;

                _cache.Set(Llave(clave), intentos + 1, TimeSpan.FromMinutes(MinutosBloqueo));
                return true;
            }
        }

        public void Reiniciar(string clave)
        {
            lock (_candado)
            {
                _cache.Remove(Llave(clave));
            }
        }

        private static string Llave(string clave) => "login-intentos:" + clave;
    }
}
