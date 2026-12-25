namespace Licoreria.Api.Services.VentasMostrador
{
    public static class CalculadoraCorte
    {
        // WinForms entrega el cambio redondeado hacia arriba a 50 centavos
        // (Mostrador.AgregarVentaMostrador), pero guarda el cambio exacto.
        // Si cambia esa regla allá, tiene que cambiar aquí.
        public static decimal CambioEntregado(decimal cambio) =>
            Math.Ceiling(cambio * 2) / 2;

        // Lo que debe haber en el cajón: el fondo más lo que entró de cada pago,
        // menos el cambio que de verdad salió. Con el total de las ventas saldría
        // un faltante de centavos en casi todos los cortes.
        public static decimal EfectivoEsperado(
            decimal fondoInicial,
            IEnumerable<(decimal Recibido, decimal Cambio)> pagos) =>
            fondoInicial + pagos.Sum(p => p.Recibido - CambioEntregado(p.Cambio));
    }
}
