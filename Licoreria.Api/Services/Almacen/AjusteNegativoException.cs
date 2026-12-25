namespace Licoreria.Api.Services.Almacen
{
    // Lleva las cantidades porque la respuesta 400 se las muestra a WinForms.
    public class AjusteNegativoException : InvalidOperationException
    {
        public int StockActual { get; }
        public int Ajuste { get; }

        public AjusteNegativoException(
            string message, int stockActual, int ajuste)
            : base(message)
        {
            StockActual = stockActual;
            Ajuste = ajuste;
        }
    }
}
