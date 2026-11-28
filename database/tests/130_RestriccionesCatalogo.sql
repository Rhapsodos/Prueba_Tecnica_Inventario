-- Las restricciones del catálogo rechazan datos inválidos con el error esperado.
-- Todo corre dentro de una transacción que se revierte: la base queda igual.
-- Los fallos se juntan en una variable de tabla (sobrevive al ROLLBACK) y se lanzan al final.
USE InventarioDB;
GO

SET XACT_ABORT OFF;
SET NOCOUNT ON;

DECLARE @fallos TABLE (Caso NVARCHAR(200), Esperado INT, Obtenido INT NULL);
DECLARE @err INT, @cat INT;

BEGIN TRANSACTION;

INSERT dbo.Categorias (Nombre) VALUES (N'Prueba restricciones');
SET @cat = SCOPE_IDENTITY();

-- PrecioUnitario negativo -> 547
SET @err = NULL;
BEGIN TRY
    INSERT dbo.Productos (SKU, Nombre, CategoriaId, PrecioUnitario) VALUES (N'TST-001', N'Prueba', @cat, -0.01);
END TRY
BEGIN CATCH SET @err = ERROR_NUMBER(); END CATCH;
IF ISNULL(@err, 0) <> 547 INSERT @fallos VALUES (N'PrecioUnitario negativo', 547, @err);

-- StockActual negativo -> 547
SET @err = NULL;
BEGIN TRY
    INSERT dbo.Productos (SKU, Nombre, CategoriaId, PrecioUnitario, StockActual) VALUES (N'TST-002', N'Prueba', @cat, 1, -1);
END TRY
BEGIN CATCH SET @err = ERROR_NUMBER(); END CATCH;
IF ISNULL(@err, 0) <> 547 INSERT @fallos VALUES (N'StockActual negativo', 547, @err);

-- StockMinimo negativo -> 547
SET @err = NULL;
BEGIN TRY
    INSERT dbo.Productos (SKU, Nombre, CategoriaId, PrecioUnitario, StockMinimo) VALUES (N'TST-003', N'Prueba', @cat, 1, -1);
END TRY
BEGIN CATCH SET @err = ERROR_NUMBER(); END CATCH;
IF ISNULL(@err, 0) <> 547 INSERT @fallos VALUES (N'StockMinimo negativo', 547, @err);

-- CategoriaId inexistente -> 547
SET @err = NULL;
BEGIN TRY
    INSERT dbo.Productos (SKU, Nombre, CategoriaId, PrecioUnitario) VALUES (N'TST-004', N'Prueba', -1, 1);
END TRY
BEGIN CATCH SET @err = ERROR_NUMBER(); END CATCH;
IF ISNULL(@err, 0) <> 547 INSERT @fallos VALUES (N'CategoriaId inexistente', 547, @err);

-- SKU duplicado (sin distinguir mayúsculas) -> 2627
SET @err = NULL;
BEGIN TRY
    INSERT dbo.Productos (SKU, Nombre, CategoriaId, PrecioUnitario) VALUES (N'TST-010', N'Prueba', @cat, 1);
    INSERT dbo.Productos (SKU, Nombre, CategoriaId, PrecioUnitario) VALUES (N'tst-010', N'Prueba', @cat, 1);
END TRY
BEGIN CATCH SET @err = ERROR_NUMBER(); END CATCH;
IF ISNULL(@err, 0) <> 2627 INSERT @fallos VALUES (N'SKU duplicado', 2627, @err);

-- Nombre de categoría duplicado, sin distinguir mayúsculas (collation CI) -> 2627
SET @err = NULL;
BEGIN TRY
    INSERT dbo.Categorias (Nombre) VALUES (N'Prueba Acentos Ñandú');
    INSERT dbo.Categorias (Nombre) VALUES (N'prueba acentos ñandú');
END TRY
BEGIN CATCH SET @err = ERROR_NUMBER(); END CATCH;
IF ISNULL(@err, 0) <> 2627 INSERT @fallos VALUES (N'Nombre de categoría duplicado (mayúsculas)', 2627, @err);

-- NULL en columna NOT NULL -> 515
SET @err = NULL;
BEGIN TRY
    INSERT dbo.Productos (SKU, Nombre, CategoriaId, PrecioUnitario) VALUES (N'TST-005', NULL, @cat, 1);
END TRY
BEGIN CATCH SET @err = ERROR_NUMBER(); END CATCH;
IF ISNULL(@err, 0) <> 515 INSERT @fallos VALUES (N'Nombre NULL en Productos', 515, @err);

SET @err = NULL;
BEGIN TRY
    INSERT dbo.Categorias (Nombre) VALUES (NULL);
END TRY
BEGIN CATCH SET @err = ERROR_NUMBER(); END CATCH;
IF ISNULL(@err, 0) <> 515 INSERT @fallos VALUES (N'Nombre NULL en Categorias', 515, @err);

-- Insert válido solo con columnas obligatorias: toma los defaults
INSERT dbo.Productos (SKU, Nombre, CategoriaId, PrecioUnitario) VALUES (N'TST-020', N'Prueba válida', @cat, 10.50);
IF NOT EXISTS (
    SELECT 1 FROM dbo.Productos
    WHERE SKU = N'TST-020'
      AND StockActual = 0 AND StockMinimo = 0 AND Activo = 1
      AND FechaModificacion IS NULL
      AND FechaCreacion BETWEEN DATEADD(MINUTE, -1, SYSUTCDATETIME()) AND SYSUTCDATETIME())
    INSERT @fallos VALUES (N'Defaults de Productos', 0, NULL);

IF NOT EXISTS (
    SELECT 1 FROM dbo.Categorias
    WHERE Id = @cat AND Activo = 1 AND FechaModificacion IS NULL
      AND FechaCreacion BETWEEN DATEADD(MINUTE, -1, SYSUTCDATETIME()) AND SYSUTCDATETIME())
    INSERT @fallos VALUES (N'Defaults de Categorias', 0, NULL);

-- Borrar una categoría con productos -> 547 (no se borra físicamente lo que tiene historial)
SET @err = NULL;
BEGIN TRY
    DELETE dbo.Categorias WHERE Id = @cat;
END TRY
BEGIN CATCH SET @err = ERROR_NUMBER(); END CATCH;
IF ISNULL(@err, 0) <> 547 INSERT @fallos VALUES (N'Borrar categoría con productos', 547, @err);

IF XACT_STATE() <> 0
    ROLLBACK TRANSACTION;

IF EXISTS (SELECT 1 FROM @fallos)
BEGIN
    DECLARE @mensaje NVARCHAR(2048) = N'Restricciones que no se comportan como se esperaba: ' + (
        SELECT STRING_AGG(Caso + N' (esperado ' + CAST(Esperado AS NVARCHAR(10))
            + N', obtenido ' + ISNULL(CAST(Obtenido AS NVARCHAR(10)), N'ninguno') + N')', N'; ')
        FROM @fallos);
    THROW 50130, @mensaje, 1;
END;

IF EXISTS (SELECT 1 FROM dbo.Productos WHERE SKU LIKE N'TST-%')
    OR EXISTS (SELECT 1 FROM dbo.Categorias WHERE Nombre LIKE N'Prueba %')
    THROW 50131, 'La prueba dejó datos: el ROLLBACK no se aplicó.', 1;
GO
