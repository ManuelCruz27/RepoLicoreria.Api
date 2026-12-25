namespace Licoreria.Api.Services.VentasMostrador
{
    // Regla de caja incumplida (409). Es un tipo propio para no confundirla con
    // las InvalidOperationException que lanza EF Core, que son errores 500.
    public class ReglaCajaException : InvalidOperationException
    {
        public ReglaCajaException(string mensaje)
            : base(mensaje) { }
    }
}
