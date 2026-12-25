namespace Licoreria.Api.Services.VentasMostrador
{
    public class CajaNoAbiertaException : ReglaCajaException
    {
        public CajaNoAbiertaException()
            : base("No tienes una caja abierta. Abre la caja antes de vender.") { }
    }
}
