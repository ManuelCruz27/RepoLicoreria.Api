namespace Licoreria.Api.Services.VentasMostrador
{
    // La referencia de la transferencia ya se usó en otra venta (409).
    public class ReferenciaRepetidaException : InvalidOperationException
    {
        public ReferenciaRepetidaException(string referencia, string folio)
            : base($"La referencia {referencia} ya se usó en la venta con folio {folio}. " +
                "Pide la clave de rastreo completa y consúltalo con un socio.") { }
    }
}
