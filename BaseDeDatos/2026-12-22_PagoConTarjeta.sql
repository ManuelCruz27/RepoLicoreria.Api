-- Pago con tarjeta: datos del voucher.
-- Ejecutar ANTES de correr la nueva versión de la API; sin estas columnas, las ventas fallan.
-- No cambia ni borra datos: los pagos anteriores quedan con estas columnas en NULL.
-- Se puede ejecutar más de una vez.
-- No agregar aquí el número completo de la tarjeta ni el CVV.
--
-- Antes de ejecutar, elige arriba la base que usa la API (DefaultConnection).

IF COL_LENGTH('dbo.VNT_Gestion_VentasPagosDetalles', 'Autorizacion') IS NULL
    ALTER TABLE dbo.VNT_Gestion_VentasPagosDetalles ADD Autorizacion VARCHAR(20) NULL;

IF COL_LENGTH('dbo.VNT_Gestion_VentasPagosDetalles', 'UltimosDigitos') IS NULL
    ALTER TABLE dbo.VNT_Gestion_VentasPagosDetalles ADD UltimosDigitos CHAR(4) NULL;

-- EXTERNA (WiFi o separada) o CABLE.
IF COL_LENGTH('dbo.VNT_Gestion_VentasPagosDetalles', 'TipoTerminal') IS NULL
    ALTER TABLE dbo.VNT_Gestion_VentasPagosDetalles ADD TipoTerminal VARCHAR(10) NULL;
GO

-- Debe devolver tres filas.
SELECT DB_NAME() AS BaseDeDatos, COLUMN_NAME, DATA_TYPE, CHARACTER_MAXIMUM_LENGTH
FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_NAME = 'VNT_Gestion_VentasPagosDetalles'
  AND COLUMN_NAME IN ('Autorizacion', 'UltimosDigitos', 'TipoTerminal');
