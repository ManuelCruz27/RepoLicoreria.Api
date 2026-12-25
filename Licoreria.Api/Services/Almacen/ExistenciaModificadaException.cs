namespace Licoreria.Api.Services.Almacen
{
    // La existencia cambió mientras se contaba: hay que revisar el conteo (409).
    public class ExistenciaModificadaException : InvalidOperationException
    {
        public int StockActual { get; }

        public ExistenciaModificadaException(string message, int stockActual)
            : base(message)
        {
            StockActual = stockActual;
        }
    }
}
