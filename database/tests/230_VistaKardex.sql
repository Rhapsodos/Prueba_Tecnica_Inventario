-- vw_Kardex cuadra con el stock actual: por producto, cada StockAnterior es el StockResultante
-- del movimiento anterior, la suma de Variacion explica el cambio y el último StockResultante
-- es Productos.StockActual. Se comprueba con los datos de ejemplo y tras nuevos movimientos.
USE InventarioDB;
GO

IF OBJECT_ID(N'dbo.vw_Kardex', N'V') IS NULL
    THROW 50230, 'No existe la vista dbo.vw_Kardex.', 1;
GO

-- Procedimiento temporal (solo vive en esta conexión) para repetir la comprobación.
CREATE PROCEDURE #ComprobarKardex
AS
BEGIN
    SET NOCOUNT ON;

    IF (SELECT COUNT(*) FROM dbo.vw_Kardex) <> (SELECT COUNT(*) FROM dbo.MovimientosInventario)
        THROW 50231, 'vw_Kardex debe tener una fila por movimiento.', 1;

    -- Secuencia 1..N sin huecos por producto, en orden cronológico.
    IF EXISTS (
        SELECT 1 FROM (
            SELECT ProductoId, Secuencia,
                   ROW_NUMBER() OVER (PARTITION BY ProductoId ORDER BY Fecha, MovimientoId) AS Esperada
            FROM dbo.vw_Kardex) AS k
        WHERE Secuencia <> Esperada)
        THROW 50232, 'Secuencia de vw_Kardex no sigue el orden cronológico.', 1;

    -- Cadena: StockAnterior = StockResultante anterior; Variacion con el signo correcto.
    IF EXISTS (
        SELECT 1 FROM (
            SELECT *, LAG(StockResultante) OVER (PARTITION BY ProductoId ORDER BY Secuencia) AS ResultanteAnterior
            FROM dbo.vw_Kardex) AS k
        WHERE (ResultanteAnterior IS NOT NULL AND StockAnterior <> ResultanteAnterior)
           OR StockResultante <> StockAnterior + Variacion
           OR Variacion <> IIF(Tipo = N'SALIDA', -Cantidad, Cantidad))
        THROW 50233, 'vw_Kardex no encadena: algún StockAnterior no es el StockResultante anterior.', 1;

    -- Cuadre con el stock actual.
    IF EXISTS (
        SELECT 1
        FROM dbo.Productos AS p
        CROSS APPLY (
            SELECT MAX(Secuencia) AS Ultima,
                   SUM(Variacion) AS Variacion,
                   MIN(IIF(Secuencia = 1, StockAnterior, NULL)) AS Inicial
            FROM dbo.vw_Kardex AS k WHERE k.ProductoId = p.Id) AS r
        OUTER APPLY (
            SELECT StockResultante FROM dbo.vw_Kardex AS k WHERE k.ProductoId = p.Id AND k.Secuencia = r.Ultima) AS u
        WHERE r.Ultima IS NOT NULL
          AND (u.StockResultante <> p.StockActual OR r.Inicial + r.Variacion <> p.StockActual))
        THROW 50234, 'El kárdex no cuadra con Productos.StockActual.', 1;
END;
GO

EXEC #ComprobarKardex;

-- Los datos de ejemplo parten de stock 0: la suma de variaciones es el stock actual.
IF EXISTS (
    SELECT 1 FROM dbo.Productos AS p
    WHERE p.StockActual <> ISNULL((SELECT SUM(Variacion) FROM dbo.vw_Kardex AS k WHERE k.ProductoId = p.Id), 0))
    THROW 50235, 'La suma de variaciones del kárdex no es el stock actual.', 1;

-- Tras nuevos movimientos (revertidos al final) el kárdex sigue cuadrando.
SET XACT_ABORT ON;
BEGIN TRANSACTION;
DECLARE @p INT = (SELECT Id FROM dbo.Productos WHERE SKU = N'PAP-002');
EXEC dbo.sp_RegistrarMovimiento @ProductoId = @p, @Tipo = N'SALIDA', @Cantidad = 7;
EXEC dbo.sp_RegistrarMovimiento @ProductoId = @p, @Tipo = N'AJUSTE', @Cantidad = -1;
EXEC dbo.sp_RegistrarMovimiento @ProductoId = @p, @Tipo = N'ENTRADA', @Cantidad = 20;
EXEC dbo.sp_RegistrarMovimiento @ProductoId = @p, @Tipo = N'AJUSTE', @Cantidad = 2;
EXEC #ComprobarKardex;
IF (SELECT StockResultante FROM dbo.vw_Kardex WHERE ProductoId = @p
    AND Secuencia = (SELECT MAX(Secuencia) FROM dbo.vw_Kardex WHERE ProductoId = @p)) <> 60 - 7 - 1 + 20 + 2
    THROW 50236, 'El kárdex de PAP-002 no refleja los movimientos nuevos.', 1;
ROLLBACK TRANSACTION;

DROP PROCEDURE #ComprobarKardex;
GO
