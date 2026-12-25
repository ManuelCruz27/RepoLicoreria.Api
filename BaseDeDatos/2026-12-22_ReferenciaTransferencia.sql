-- Pago con transferencia: guarda la referencia y evita usar un comprobante dos veces.
-- Ejecutar ANTES de correr la nueva versión de la API; sin esta columna, las ventas fallan.
-- No cambia ni borra datos: los pagos anteriores quedan con Referencia en NULL.
-- Se puede ejecutar más de una vez.
--
-- Antes de ejecutar, elige arriba la base que usa la API (DefaultConnection).

SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

IF COL_LENGTH('dbo.VNT_Gestion_VentasPagosDetalles', 'Referencia') IS NULL
    ALTER TABLE dbo.VNT_Gestion_VentasPagosDetalles ADD Referencia VARCHAR(50) NULL;
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = 'UX_VNT_Gestion_VentasPagosDetalles_Referencia'
      AND object_id = OBJECT_ID('dbo.VNT_Gestion_VentasPagosDetalles'))
    CREATE UNIQUE INDEX UX_VNT_Gestion_VentasPagosDetalles_Referencia
        ON dbo.VNT_Gestion_VentasPagosDetalles (Referencia)
        WHERE Referencia IS NOT NULL;
GO

-- Debe devolver una fila con el nombre del índice.
SELECT DB_NAME() AS BaseDeDatos, name AS Indice
FROM sys.indexes
WHERE name = 'UX_VNT_Gestion_VentasPagosDetalles_Referencia';
