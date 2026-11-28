-- sp_RegistrarMovimiento: las entradas suben el stock, las salidas lo bajan y los ajustes suman o
-- restan (dentro de una transacción que se revierte); cada error tiene su número y un fallo no deja
-- cambios (se llama sin transacción externa, así el procedimiento usa la suya).
USE InventarioDB;
GO

SET XACT_ABORT OFF;
SET NOCOUNT ON;

DECLARE @fallos TABLE (Caso NVARCHAR(300));
DECLARE @p INT = (SELECT Id FROM dbo.Productos WHERE SKU = N'HER-001');
DECLARE @stock0 INT = (SELECT StockActual FROM dbo.Productos WHERE Id = @p);
DECLARE @movs0 INT = (SELECT COUNT(*) FROM dbo.MovimientosInventario);
DECLARE @id BIGINT, @res INT, @err INT, @msg NVARCHAR(2048);

---------------------------------------------------------------- casos válidos
BEGIN TRANSACTION;

EXEC dbo.sp_RegistrarMovimiento @ProductoId = @p, @Tipo = N'ENTRADA', @Cantidad = 10,
    @Motivo = N'Prueba', @Referencia = N'TST-1', @Usuario = N'prueba',
    @MovimientoId = @id OUTPUT, @StockResultante = @res OUTPUT;
IF (SELECT StockActual FROM dbo.Productos WHERE Id = @p) <> @stock0 + 10 OR @res <> @stock0 + 10
    INSERT @fallos VALUES (N'ENTRADA no sube el stock');
IF NOT EXISTS (SELECT 1 FROM dbo.MovimientosInventario
               WHERE Id = @id AND ProductoId = @p AND Tipo = N'ENTRADA' AND Cantidad = 10
                 AND StockAnterior = @stock0 AND StockResultante = @stock0 + 10
                 AND Motivo = N'Prueba' AND Referencia = N'TST-1' AND Usuario = N'prueba'
                 AND Fecha BETWEEN DATEADD(MINUTE, -1, SYSUTCDATETIME()) AND SYSUTCDATETIME())
    INSERT @fallos VALUES (N'ENTRADA no guarda el movimiento completo');
IF NOT EXISTS (SELECT 1 FROM dbo.Productos WHERE Id = @p AND FechaModificacion IS NOT NULL)
    INSERT @fallos VALUES (N'No actualiza Productos.FechaModificacion');

EXEC dbo.sp_RegistrarMovimiento @ProductoId = @p, @Tipo = N'SALIDA', @Cantidad = 4, @StockResultante = @res OUTPUT;
IF (SELECT StockActual FROM dbo.Productos WHERE Id = @p) <> @stock0 + 6 OR @res <> @stock0 + 6
    INSERT @fallos VALUES (N'SALIDA no baja el stock');

EXEC dbo.sp_RegistrarMovimiento @ProductoId = @p, @Tipo = N'AJUSTE', @Cantidad = -3, @StockResultante = @res OUTPUT;
IF (SELECT StockActual FROM dbo.Productos WHERE Id = @p) <> @stock0 + 3 OR @res <> @stock0 + 3
    INSERT @fallos VALUES (N'AJUSTE negativo no resta');

EXEC dbo.sp_RegistrarMovimiento @ProductoId = @p, @Tipo = N'AJUSTE', @Cantidad = 5, @StockResultante = @res OUTPUT;
IF (SELECT StockActual FROM dbo.Productos WHERE Id = @p) <> @stock0 + 8 OR @res <> @stock0 + 8
    INSERT @fallos VALUES (N'AJUSTE positivo no suma');

EXEC dbo.sp_RegistrarMovimiento @ProductoId = @p, @Tipo = N' entrada ', @Cantidad = 1, @MovimientoId = @id OUTPUT;
IF NOT EXISTS (SELECT 1 FROM dbo.MovimientosInventario WHERE Id = @id AND Tipo COLLATE Latin1_General_BIN2 = N'ENTRADA')
    INSERT @fallos VALUES (N'El tipo no se normaliza a mayúsculas');

-- Una SALIDA que deja el stock exactamente en 0 es válida.
SET @res = (SELECT StockActual FROM dbo.Productos WHERE Id = @p);
EXEC dbo.sp_RegistrarMovimiento @ProductoId = @p, @Tipo = N'SALIDA', @Cantidad = @res, @StockResultante = @res OUTPUT;
IF @res <> 0 OR (SELECT StockActual FROM dbo.Productos WHERE Id = @p) <> 0
    INSERT @fallos VALUES (N'SALIDA de todo el stock no lo deja en 0');

IF (SELECT COUNT(*) FROM dbo.MovimientosInventario) <> @movs0 + 6
    INSERT @fallos VALUES (N'No se guardó un movimiento por llamada');

ROLLBACK TRANSACTION;

---------------------------------------------------------------- errores (sin transacción externa)
DECLARE @casos TABLE (Orden INT IDENTITY, Caso NVARCHAR(200), ProductoId INT NULL, Tipo NVARCHAR(10) NULL, Cantidad INT NULL, Esperado INT);
INSERT @casos (Caso, ProductoId, Tipo, Cantidad, Esperado) VALUES
    (N'SALIDA mayor al stock',          @p,   N'SALIDA',   @stock0 + 1,    52005),
    (N'AJUSTE que deja stock negativo', @p,   N'AJUSTE',   -(@stock0 + 1), 52005),
    (N'Producto inexistente',           -1,   N'ENTRADA',  1,              52003),
    (N'Producto NULL',                  NULL, N'ENTRADA',  1,              52003),
    (N'Tipo desconocido',               @p,   N'TRASPASO', 1,              52001),
    (N'Tipo NULL',                      @p,   NULL,        1,              52001),
    (N'ENTRADA con cantidad 0',         @p,   N'ENTRADA',  0,              52002),
    (N'SALIDA con cantidad negativa',   @p,   N'SALIDA',   -1,             52002),
    (N'AJUSTE con cantidad 0',          @p,   N'AJUSTE',   0,              52002),
    (N'Cantidad NULL',                  @p,   N'ENTRADA',  NULL,           52002),
    (N'Stock por encima de INT',        @p,   N'ENTRADA',  2147483647,     52006);

DECLARE @orden INT = 0, @caso NVARCHAR(200), @pid INT, @tipo NVARCHAR(10), @cant INT, @esperado INT;
WHILE 1 = 1
BEGIN
    SELECT TOP (1) @orden = Orden, @caso = Caso, @pid = ProductoId, @tipo = Tipo, @cant = Cantidad, @esperado = Esperado
    FROM @casos WHERE Orden > @orden ORDER BY Orden;
    IF @@ROWCOUNT = 0 BREAK;

    -- Con stock 0 la entrada de INT máximo no desborda: se prueba solo si hay stock.
    IF @esperado = 52006 AND @stock0 = 0 CONTINUE;

    SET @err = NULL; SET @msg = NULL; SET @id = -1;
    BEGIN TRY
        EXEC dbo.sp_RegistrarMovimiento @ProductoId = @pid, @Tipo = @tipo, @Cantidad = @cant, @MovimientoId = @id OUTPUT;
    END TRY
    BEGIN CATCH
        SELECT @err = ERROR_NUMBER(), @msg = ERROR_MESSAGE();
    END CATCH;

    IF ISNULL(@err, 0) <> @esperado
        INSERT @fallos VALUES (CONCAT(@caso, N': se esperaba ', @esperado, N', se obtuvo ', ISNULL(CAST(@err AS NVARCHAR(10)), N'ninguno'), N' ', @msg));
    IF @@TRANCOUNT <> 0
        INSERT @fallos VALUES (CONCAT(@caso, N': dejó una transacción abierta'));
END;

-- Producto inactivo: se desactiva dentro de una transacción que luego se revierte.
SET @err = NULL;
BEGIN TRANSACTION;
UPDATE dbo.Productos SET Activo = 0 WHERE Id = @p;
BEGIN TRY
    EXEC dbo.sp_RegistrarMovimiento @ProductoId = @p, @Tipo = N'ENTRADA', @Cantidad = 1;
END TRY
BEGIN CATCH
    SET @err = ERROR_NUMBER();
END CATCH;
IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
IF ISNULL(@err, 0) <> 52004
    INSERT @fallos VALUES (CONCAT(N'Producto inactivo: se esperaba 52004, se obtuvo ', ISNULL(CAST(@err AS NVARCHAR(10)), N'ninguno')));

-- El mensaje de stock insuficiente es claro.
SET @msg = NULL;
BEGIN TRY
    EXEC dbo.sp_RegistrarMovimiento @ProductoId = @p, @Tipo = N'SALIDA', @Cantidad = 999999;
END TRY
BEGIN CATCH
    SET @msg = ERROR_MESSAGE();
END CATCH;
IF @msg IS NULL OR @msg NOT LIKE N'Stock insuficiente%'
    INSERT @fallos VALUES (CONCAT(N'Mensaje de stock insuficiente poco claro: ', @msg));

-- Ningún fallo dejó cambios.
IF (SELECT StockActual FROM dbo.Productos WHERE Id = @p) <> @stock0
    INSERT @fallos VALUES (N'Un movimiento fallido cambió el stock');
IF (SELECT COUNT(*) FROM dbo.MovimientosInventario) <> @movs0
    INSERT @fallos VALUES (N'Un movimiento fallido (o la prueba) dejó filas');
IF NOT EXISTS (SELECT 1 FROM dbo.Productos WHERE Id = @p AND Activo = 1)
    INSERT @fallos VALUES (N'La prueba dejó el producto inactivo');

IF EXISTS (SELECT 1 FROM @fallos)
BEGIN
    DECLARE @mensaje NVARCHAR(2048) = N'sp_RegistrarMovimiento: ' + (SELECT STRING_AGG(Caso, N'; ') FROM @fallos);
    THROW 50210, @mensaje, 1;
END;
GO
