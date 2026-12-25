-- Agrega el IEPS de las bebidas light (con edulcorante) a la tabla dbo.IEPS.
-- Cuota de 2026: $1.50 por litro. Tipo C = cuota por litro, igual que las de azúcar.
-- Sin este registro el alta de productos funciona, pero la opción Light queda desactivada.
-- Se puede ejecutar más de una vez. No cambia los registros que ya existen.
--
-- Antes de ejecutar, elige arriba la base que usa la API (DefaultConnection).

SET NOCOUNT ON;

IF NOT EXISTS (
    SELECT 1 FROM dbo.IEPS
    WHERE Tipo = 'C' AND IEPSId > 5 AND Descripcion LIKE '%edulcorante%')
BEGIN
    IF COLUMNPROPERTY(OBJECT_ID('dbo.IEPS'), 'IEPSId', 'IsIdentity') = 1
        EXEC('INSERT INTO dbo.IEPS (Descripcion, Tipo, Valor, Status)
              VALUES (''Bebidas light con edulcorante'', ''C'', 1.5000, 1)');
    ELSE
        EXEC('INSERT INTO dbo.IEPS (IEPSId, Descripcion, Tipo, Valor, Status)
              SELECT MAX(IEPSId) + 1, ''Bebidas light con edulcorante'', ''C'', 1.5000, 1
              FROM dbo.IEPS');
END

-- Revisa que las tasas de 2026 estén bien: 26.5, 30 y 53 en alcohol (T),
-- 3.0818 por litro en azúcar y 1.5000 por litro en light (C).
SELECT DB_NAME() AS BaseDeDatos, IEPSId, Descripcion, Tipo, Valor, Status
FROM dbo.IEPS
ORDER BY IEPSId;
