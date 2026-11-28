-- vw_StockActual: una fila por producto, con su categoría, su stock y la marca de bajo stock mínimo
-- (StockActual < StockMinimo).
USE InventarioDB;
GO

IF OBJECT_ID(N'dbo.vw_StockActual', N'V') IS NULL
    THROW 50220, 'No existe la vista dbo.vw_StockActual.', 1;

IF (SELECT COUNT(*) FROM dbo.vw_StockActual) <> (SELECT COUNT(*) FROM dbo.Productos)
    THROW 50221, 'vw_StockActual debe tener una fila por producto.', 1;

IF EXISTS (
    SELECT 1
    FROM dbo.Productos AS p
    JOIN dbo.Categorias AS c ON c.Id = p.CategoriaId
    LEFT JOIN dbo.vw_StockActual AS v ON v.ProductoId = p.Id
    WHERE v.ProductoId IS NULL
       OR v.SKU <> p.SKU
       OR v.NombreProducto <> p.Nombre
       OR v.CategoriaId <> p.CategoriaId
       OR v.NombreCategoria <> c.Nombre
       OR v.PrecioUnitario <> p.PrecioUnitario
       OR v.StockActual <> p.StockActual
       OR v.StockMinimo <> p.StockMinimo
       OR v.Activo <> p.Activo
       OR v.BajoStockMinimo <> IIF(p.StockActual < p.StockMinimo, 1, 0))
    THROW 50222, 'vw_StockActual no coincide con Productos y Categorias.', 1;

-- Con los datos de ejemplo, estos cuatro quedan bajo su mínimo y los demás no.
IF (SELECT STRING_AGG(SKU, N',') WITHIN GROUP (ORDER BY SKU) FROM dbo.vw_StockActual WHERE BajoStockMinimo = 1)
    IS DISTINCT FROM N'ALI-002,HER-002,LIM-004,PAP-001'
    THROW 50223, 'Con los datos de ejemplo, bajo el mínimo deben quedar ALI-002, HER-002, LIM-004 y PAP-001.', 1;

-- Stock igual al mínimo no se marca; uno menos sí (dentro de una transacción que se revierte).
SET NOCOUNT ON;
DECLARE @p INT = (SELECT Id FROM dbo.Productos WHERE SKU = N'ELE-002'), @fallo NVARCHAR(200) = NULL;
BEGIN TRANSACTION;
UPDATE dbo.Productos SET StockMinimo = StockActual WHERE Id = @p;
IF (SELECT BajoStockMinimo FROM dbo.vw_StockActual WHERE ProductoId = @p) <> 0
    SET @fallo = N'Stock igual al mínimo no debe marcarse como bajo.';
UPDATE dbo.Productos SET StockMinimo = StockActual + 1 WHERE Id = @p;
IF (SELECT BajoStockMinimo FROM dbo.vw_StockActual WHERE ProductoId = @p) <> 1
    SET @fallo = N'Stock por debajo del mínimo debe marcarse como bajo.';
ROLLBACK TRANSACTION;

IF @fallo IS NOT NULL
    THROW 50224, @fallo, 1;
GO
