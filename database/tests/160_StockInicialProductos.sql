-- Un producto nuevo con StockActual distinto de 0 se rechaza (52010) y no queda nada; con 0
-- (o sin indicarlo) se inserta. Actualizar el stock de un producto existente no se ve afectado.
USE InventarioDB;
GO

SET NOCOUNT ON;
DECLARE @fallos NVARCHAR(2000) = N'', @err INT, @cat INT = (SELECT MIN(Id) FROM dbo.Categorias);
DECLARE @productos INT = (SELECT COUNT(*) FROM dbo.Productos);

IF OBJECT_ID(N'dbo.TR_Productos_StockInicialCero', N'TR') IS NULL
    SET @fallos += N'No existe el trigger TR_Productos_StockInicialCero; ';

-- Sin transacción externa: el trigger revierte el INSERT completo.
SET @err = NULL;
BEGIN TRY
    INSERT dbo.Productos (SKU, Nombre, CategoriaId, PrecioUnitario, StockActual) VALUES (N'TST-STK-1', N'Prueba', @cat, 1, 5);
END TRY
BEGIN CATCH
    SET @err = ERROR_NUMBER();
END CATCH;
IF ISNULL(@err, 0) <> 52010 SET @fallos += CONCAT(N'StockActual 5 al insertar: se esperaba 52010, se obtuvo ', ISNULL(@err, 0), N'; ');

-- Varias filas en un solo INSERT: si una trae stock, no entra ninguna.
SET @err = NULL;
BEGIN TRY
    INSERT dbo.Productos (SKU, Nombre, CategoriaId, PrecioUnitario, StockActual)
    VALUES (N'TST-STK-2', N'Prueba', @cat, 1, 0), (N'TST-STK-3', N'Prueba', @cat, 1, 1);
END TRY
BEGIN CATCH
    SET @err = ERROR_NUMBER();
END CATCH;
IF ISNULL(@err, 0) <> 52010 SET @fallos += CONCAT(N'INSERT de varias filas: se esperaba 52010, se obtuvo ', ISNULL(@err, 0), N'; ');

IF (SELECT COUNT(*) FROM dbo.Productos) <> @productos OR EXISTS (SELECT 1 FROM dbo.Productos WHERE SKU LIKE N'TST-STK-%')
    SET @fallos += N'Un INSERT rechazado dejó filas; ';

-- Con stock 0 (explícito o por defecto) sí entra; luego el stock puede cambiar. Todo se revierte.
BEGIN TRANSACTION;
BEGIN TRY
    INSERT dbo.Productos (SKU, Nombre, CategoriaId, PrecioUnitario, StockActual) VALUES (N'TST-STK-4', N'Prueba', @cat, 1, 0);
    INSERT dbo.Productos (SKU, Nombre, CategoriaId, PrecioUnitario) VALUES (N'TST-STK-5', N'Prueba', @cat, 1);
    UPDATE dbo.Productos SET StockActual = 7 WHERE SKU = N'TST-STK-4';
END TRY
BEGIN CATCH
    SET @fallos += CONCAT(N'Insertar con stock 0 o actualizar el stock falló: ', ERROR_MESSAGE(), N'; ');
END CATCH;
IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;

IF @fallos <> N''
BEGIN
    SET @fallos = N'Stock inicial de productos: ' + @fallos;
    THROW 50160, @fallos, 1;
END;
GO
