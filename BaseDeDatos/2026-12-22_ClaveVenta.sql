-- F-02: evita registrar dos veces la misma venta.
-- Ejecutar ANTES de correr la nueva versión de la API; sin esta columna, las ventas fallan.
-- No cambia ni borra datos: las ventas anteriores quedan con ClaveVenta en NULL.
-- Se puede ejecutar más de una vez.
--
-- Antes de ejecutar, elige arriba la base que usa la API (DefaultConnection).

SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

IF COL_LENGTH('dbo.VNT_Gestion_Ventas', 'ClaveVenta') IS NULL
    ALTER TABLE dbo.VNT_Gestion_Ventas ADD ClaveVenta UNIQUEIDENTIFIER NULL;
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = 'UX_VNT_Gestion_Ventas_ClaveVenta'
      AND object_id = OBJECT_ID('dbo.VNT_Gestion_Ventas'))
    CREATE UNIQUE INDEX UX_VNT_Gestion_Ventas_ClaveVenta
        ON dbo.VNT_Gestion_Ventas (ClaveVenta)
        WHERE ClaveVenta IS NOT NULL;
GO

-- Debe devolver una fila con el nombre del índice.
SELECT DB_NAME() AS BaseDeDatos, name AS Indice
FROM sys.indexes
WHERE name = 'UX_VNT_Gestion_Ventas_ClaveVenta';
