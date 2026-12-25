namespace Licoreria.Api.Services.VentasMostrador
{
    // La autorización de la tarjeta ya se usó hoy en otra venta (409).
    public class AutorizacionRepetidaException : InvalidOperationException
    {
        public AutorizacionRepetidaException(string autorizacion, string folio)
            : base($"La autorización {autorizacion} ya se usó hoy en la venta con folio {folio}. " +
                "Revisa que el voucher sea el de este cobro.") { }
    }
}
