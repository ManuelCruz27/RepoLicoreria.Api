using Licoreria.Api.Data.AlmacenDATA;
using Licoreria.Api.Data.VentasDATA;
using Licoreria.Api.Dto.VentasMostradorDto;
using Licoreria.Api.Entities.Almacen.Inventatio;
using Licoreria.Api.Entities.VentasMostrador;
using Licoreria.Api.Services.VentasMostrador.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Licoreria.Api.Services.VentasMostrador
{
    public class VentaService : IVentaService
    {
        private readonly LicoreriaVentasDbContext _dbVentas;
        private readonly IInventarioService _inventarioService;
        
        private const int CLIENTE_MOSTRADOR_ID = 1;
        // TODO: reemplazar por la función que obtenga la caja abierta del usuario
        private const int CAJA_DEFAULT_ID = 1;
        public VentaService(
        LicoreriaVentasDbContext dbVentas,
        IInventarioService inventarioService)
        {
            _dbVentas = dbVentas;
            _inventarioService = inventarioService;
        }

        public async Task<ResultadoVentaDto> RegistrarVentaAsync(
            GestionVentasMostradorDto dto)
        {
            // =====================================
            // PASOS 1 - 3
            // Validaciones y cálculos
            // =====================================

            if (dto.Productos == null ||
                dto.Productos.Count == 0)
                throw new ArgumentException(
                    "La venta debe contener productos.");

            if (dto.Pagos == null ||
                dto.Pagos.Count == 0)
                    throw new ArgumentException(
                        "La venta debe contener al menos un método de pago.");

            if (dto.Productos.Any(p => p.Cantidad <= 0))
                throw new ArgumentException("Todas las cantidades deben ser mayores a cero.");

            // El inventario maneja enteros: no permitir 1.5 botellas
            if (dto.Productos.Any(p => p.Cantidad % 1 != 0))
                throw new ArgumentException("Las cantidades deben ser números enteros.");

            // El total de la venta debe cuadrar con la suma de las líneas
            var totalLineas = dto.Productos.Sum(p => p.TotalLinea);
            if (totalLineas != dto.Total)
                throw new ArgumentException(
                    $"La suma de los productos ({totalLineas:C2}) " +
                    $"no coincide con el total de la venta ({dto.Total:C2}).");


            var totalPagado = dto.Pagos.Sum(p => p.Monto);
            if (totalPagado != dto.Total)
                throw new ArgumentException(
                    $"El monto pagado ({totalPagado:C2}) " +
                    $"no coincide con el total de la venta ({dto.Total:C2}).");

            if (dto.Pagos.Any(p => p.MontoRecibido < p.Monto))
                throw new ArgumentException("El monto recibido no puede ser menor al monto del pago.");

            // Una sola fecha para toda la venta (venta, pagos y ticket quedan con la misma hora)
            var ahora = DateTime.Now;

            using var tx = 
                await _dbVentas.Database.BeginTransactionAsync();

            try
            {
                // =====================================
                // PASO 4
                // INSERT VNT_Gestion_Ventas
                // =====================================

                var ventaMostrador = new VNT_Gestion_Ventas
                {
                    SucursalId = dto.SucursalId,
                    UsuarioId = dto.UsuarioId,
                    
                    // Si no viene cliente, se asigna el Cliente Mostrador
                    ClienteId = dto.ClienteId ?? CLIENTE_MOSTRADOR_ID,

                    FechaVenta = ahora,

                    /**
                     * calcular subtotal
                     * Subtotal = Total / 1.16

                        Subtotal = 90.48 / 1.16
                        Subtotal = 78.00

                        calcular el iva
                        IVA = Total - Subtotal

                        IVA = 90.48 - 78.00
                        IVA = 12.48
                     */

                    Subtotal = dto.Subtotal,
                    Descuento = dto.Descuento,
                    IVA = dto.IVA,
                    Total = dto.Total,

                    EstatusId = 1, // PAGADO

                    Observaciones = dto.Observaciones,

                    FechaCreacion = ahora,

                    CajaId = CAJA_DEFAULT_ID // después: dto.CajaId / función

                };

                // Preparar INSERT
                _dbVentas.VNT_Gestion_Ventas.Add(ventaMostrador);

                //ejecutar insert en sql
                await _dbVentas.SaveChangesAsync();

                // En este momento EF ya tiene el VentaId generado
                int ventaId = ventaMostrador.VentaId;

                // =====================================
                // PASO 5
                // INSERT VNT_Gestion_VentasDetalle
                // =====================================
                var detalles = dto.Productos
                  .Select(producto =>
                      new VNT_Gestion_VentasDetalle
                      {
                          VentaId = ventaId,
                          ProductoId = producto.ProductoId,
                          Producto = producto.Producto,
                          Cantidad = producto.Cantidad,
                          PrecioUnitario = producto.PrecioUnitario,
                          PorcentajeDescuento = producto.PorcentajeDescuento,
                          MontoDescuento = producto.MontoDescuento,
                          PorcentajeIVA = producto.PorcentajeIVA,
                          MontoIVA = producto.MontoIVA,
                          Subtotal = producto.Subtotal,
                          TotalLinea = producto.TotalLinea
                      })
                  .ToList();

                    _dbVentas.VNT_Gestion_VentasDetalle
                        .AddRange(detalles);
                await _dbVentas.SaveChangesAsync();

                var prueba = await _dbVentas.VNT_Gestion_VentasDetalle
                .Where(x => x.VentaId == ventaId)
                .ToListAsync();

                if (prueba.Count == 0)
                {
                    throw new Exception(
                        $"EF no encontró detalles para VentaId {ventaId}");
                }
                // =====================================
                // PASO 6
                // Aquí irá VNT_Gestion_VentasPagosDetalles
                // =====================================
                var pagos = dto.Pagos
                    .Select(pago => new VNT_Gestion_VentasPagosDetalles
                    {
                        VentaId = ventaId,
                        MetodoPagoId = pago.MetodoPagoId,

                        Monto = pago.Monto,
                        MontoRecibido = pago.MontoRecibido,
                        Cambio = pago.Cambio,

                        FechaMovimiento = ahora
                    })
                    .ToList();

                _dbVentas.VNT_Gestion_VentasPagosDetalles
                    .AddRange(pagos);

            
                await _dbVentas.SaveChangesAsync();


                // =====================================
                // PASO 7
                // INSERT VNT_Gestion_Tickets
                // =====================================

                // Buscar la serie activa correspondiente a la sucursal
                var serieTicketId = await _dbVentas.VNT_SerieTicket
                    .Where(s => s.SucursalId == dto.SucursalId && s.Activa)
                    .Select(s => (int?)s.SerieTicketId)
                    .FirstOrDefaultAsync();

                // Incrementar el folio directo en SQL (UPDATE ... SET FolioActual = FolioActual + 1).
                // El UPDATE bloquea la fila hasta el Commit, así dos cajas
                // cobrando al mismo tiempo nunca obtienen el mismo folio.
                // (Requiere EF Core 7 o superior)
                await _dbVentas.VNT_SerieTicket
                    .Where(s => s.SerieTicketId == serieTicketId)
                    .ExecuteUpdateAsync(s =>
                        s.SetProperty(x => x.FolioActual, x => x.FolioActual + 1));

                if (serieTicketId == null)
                    throw new InvalidOperationException(
                        $"No existe una serie de ticket activa para la sucursal {dto.SucursalId}.");

                var serie = await _dbVentas.VNT_SerieTicket
                   .Where(s => s.SerieTicketId == serieTicketId)
                   .Select(s => new { s.Serie, s.FolioActual })
                   .FirstAsync();


                // Obtener el siguiente folio
                int nuevoFolio = serie.FolioActual + 1;

                // Crear el folio que se mostrará en el ticket
                string folioTicket =
                    $"{serie.Serie}-{nuevoFolio:D6}";

                var ticket = new VNT_Gestion_Tickets
                {
                    VentaId = ventaId,
                    SucursalId = dto.SucursalId,
                    SerieTicketId = serieTicketId.Value,
                    Folio = nuevoFolio,
                    FolioTicket = folioTicket,
                    UsuarioId = dto.UsuarioId,
                    FechaCreacion = ahora,
                    Impresiones = 0,
                    Estatus = true
                };

                _dbVentas.VNT_Gestion_Tickets.Add(ticket);
                await _dbVentas.SaveChangesAsync();

                // =====================================
                // PASO 8 Y 9
                // DESCONTAR INVENTARIO
                // REGISTRAR MOVIMIENTO
                // =====================================

                foreach (var producto in dto.Productos)
                {
                    await _inventarioService.DescontarInventarioVentaAsync(
                        producto.ProductoId,
                        dto.SucursalId,
                        (int)producto.Cantidad,
                        dto.UsuarioId,
                        ventaId);
                }

                // Por ahora terminamos aquí el paso 10
                await tx.CommitAsync();

                return new ResultadoVentaDto
                {
                    VentaId = ventaId,
                    FolioTicket = folioTicket, // agregar la propiedad al DTO si no existe
                    Mensaje = "Venta registrada correctamente"
                };
            }
            catch(DbUpdateException ex)
            {
                await tx.RollbackAsync();

                var errorReal = ex.GetBaseException();
                throw new Exception($"Error SQL al registar la venta: {errorReal.Message}, ex");
            }
            catch
            {
                // Errores de negocio (sin stock, sin serie, etc.) se relanzan tal cual,
                // así el controller puede regresar 400 en lugar de 500
                await tx.RollbackAsync();
                throw;
            }
        }


    }
}
