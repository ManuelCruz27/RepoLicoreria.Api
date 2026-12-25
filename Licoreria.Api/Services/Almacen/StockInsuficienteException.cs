namespace Licoreria.Api.Services.Almacen
{
    // Lleva las cantidades porque la respuesta 400 se las muestra a WinForms.
    public class StockInsuficienteException : InvalidOperationException
    {
        public int StockActual { get; }
        public int CantidadSolicitada { get; }

        public StockInsuficienteException(
            string message, int stockActual, int cantidadSolicitada)
            : base(message)
        {
            StockActual = stockActual;
            CantidadSolicitada = cantidadSolicitada;
        }
    }
}
