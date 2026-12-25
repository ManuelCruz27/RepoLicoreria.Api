namespace Licoreria.Api.Services.VentasMostrador
{
    // Llegó una clave ya usada, pero con otros productos u otro total (409).
    public class VentaDuplicadaException : InvalidOperationException
    {
        public VentaDuplicadaException(string folio, decimal total)
            : base($"Este ticket ya se cobró con el folio {folio} por ${total:0.00}, y después cambió. " +
                "Cancélalo y captura en un ticket nuevo solo lo que falte cobrar.") { }
    }
}
