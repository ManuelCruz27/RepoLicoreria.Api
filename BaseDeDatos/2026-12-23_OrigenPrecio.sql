-- Guarda cómo se obtuvo el precio de cada producto.
-- Ejecutar ANTES de correr la nueva versión de la API; sin estas columnas, no se
-- pueden agregar, editar ni dar de baja productos.
-- No cambia ni borra datos: los productos anteriores quedan con las columnas en NULL.
-- Se puede ejecutar más de una vez.
--
-- PorcentajeGanancia:    la ganancia elegida, por ejemplo 65.
-- FormaCosto:            CON_IMPUESTOS, SIN_IVA (con IEPS incluido) o SIN_IMPUESTOS.
-- PrecioCompraCapturado: el costo tal como se escribió. PrecioCompra va sin impuestos.
--
-- Antes de ejecutar, elige arriba la base que usa la API (DefaultConnection).

IF COL_LENGTH('dbo.ALM_Productos', 'PorcentajeGanancia') IS NULL
    ALTER TABLE dbo.ALM_Productos ADD PorcentajeGanancia DECIMAL(5, 2) NULL;
GO

IF COL_LENGTH('dbo.ALM_Productos', 'FormaCosto') IS NULL
    ALTER TABLE dbo.ALM_Productos ADD FormaCosto VARCHAR(20) NULL;
GO

IF COL_LENGTH('dbo.ALM_Productos', 'PrecioCompraCapturado') IS NULL
    ALTER TABLE dbo.ALM_Productos ADD PrecioCompraCapturado DECIMAL(10, 2) NULL;
GO

IF OBJECT_ID('dbo.CK_ALM_Productos_FormaCosto', 'C') IS NULL
    ALTER TABLE dbo.ALM_Productos ADD CONSTRAINT CK_ALM_Productos_FormaCosto
        CHECK (FormaCosto IN ('CON_IMPUESTOS', 'SIN_IVA', 'SIN_IMPUESTOS'));
GO

-- Debe devolver tres filas.
SELECT DB_NAME() AS BaseDeDatos, name AS Columna
FROM sys.columns
WHERE object_id = OBJECT_ID('dbo.ALM_Productos')
  AND name IN ('PorcentajeGanancia', 'FormaCosto', 'PrecioCompraCapturado');
