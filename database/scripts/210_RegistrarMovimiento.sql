-- sp_RegistrarMovimiento: guarda un movimiento y actualiza Productos.StockActual en una sola
-- transacción, con la fila del producto bloqueada (UPDLOCK) para que dos movimientos simultáneos
-- del mismo producto no se pisen.
--
-- Errores (mensajes claros en español):
--   52001 tipo no válido (ENTRADA, SALIDA o AJUSTE; se aceptan minúsculas y espacios)
--   52002 cantidad no válida (> 0 en ENTRADA y SALIDA; distinta de 0 en AJUSTE, que suma o resta)
--   52003 el producto no existe
--   52004 el producto está inactivo
--   52005 stock insuficiente: el movimiento dejaría el stock negativo
--   52006 el stock superaría el máximo de INT
--
-- Si quien llama ya abrió una transacción, el procedimiento se une a ella y no hace COMMIT ni
-- ROLLBACK; ante un error (XACT_ABORT ON) esa transacción queda condenada y quien llama la revierte.
USE InventarioDB;
GO

CREATE OR ALTER PROCEDURE dbo.sp_RegistrarMovimiento
    @ProductoId      INT,
    @Tipo            NVARCHAR(10),
    @Cantidad        INT,
    @Motivo          NVARCHAR(250) = NULL,
    @Referencia      NVARCHAR(100) = NULL,
    @Usuario         NVARCHAR(100) = NULL,
    @MovimientoId    BIGINT        = NULL OUTPUT,
    @StockResultante INT           = NULL OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @abreTransaccion BIT = IIF(@@TRANCOUNT = 0, 1, 0);
    DECLARE @tipoNormalizado NVARCHAR(10) = UPPER(LTRIM(RTRIM(@Tipo)));
    DECLARE @stockAnterior INT, @activo BIT, @nuevoStock BIGINT, @mensaje NVARCHAR(2048);

    SET @MovimientoId = NULL;
    SET @StockResultante = NULL;

    IF @tipoNormalizado IS NULL OR @tipoNormalizado NOT IN (N'ENTRADA', N'SALIDA', N'AJUSTE')
    BEGIN
        SET @mensaje = CONCAT(N'Tipo de movimiento no válido: ''', @Tipo, N'''. Use ENTRADA, SALIDA o AJUSTE.');
        THROW 52001, @mensaje, 1;
    END;

    IF @Cantidad IS NULL OR (@tipoNormalizado IN (N'ENTRADA', N'SALIDA') AND @Cantidad <= 0)
    BEGIN
        SET @mensaje = CONCAT(N'Cantidad no válida para ', @tipoNormalizado, N': ', ISNULL(CAST(@Cantidad AS NVARCHAR(12)), N'NULL'),
                              N'. Debe ser un entero mayor que 0.');
        THROW 52002, @mensaje, 1;
    END;

    IF @tipoNormalizado = N'AJUSTE' AND @Cantidad = 0
        THROW 52002, N'Cantidad no válida para AJUSTE: 0. Use un entero positivo para sumar o negativo para restar.', 1;

    BEGIN TRY
        IF @abreTransaccion = 1
            BEGIN TRANSACTION;

        SELECT @stockAnterior = StockActual, @activo = Activo
        FROM dbo.Productos WITH (UPDLOCK, ROWLOCK)
        WHERE Id = @ProductoId;

        IF @stockAnterior IS NULL
        BEGIN
            SET @mensaje = CONCAT(N'El producto ', ISNULL(CAST(@ProductoId AS NVARCHAR(12)), N'NULL'), N' no existe.');
            THROW 52003, @mensaje, 1;
        END;

        IF @activo = 0
        BEGIN
            SET @mensaje = CONCAT(N'El producto ', @ProductoId, N' está inactivo: no admite movimientos.');
            THROW 52004, @mensaje, 1;
        END;

        SET @nuevoStock = CAST(@stockAnterior AS BIGINT)
                        + IIF(@tipoNormalizado = N'SALIDA', -CAST(@Cantidad AS BIGINT), CAST(@Cantidad AS BIGINT));

        IF @nuevoStock < 0
        BEGIN
            SET @mensaje = CONCAT(N'Stock insuficiente para el producto ', @ProductoId, N': hay ', @stockAnterior,
                                  N' y el movimiento ', @tipoNormalizado, N' de ', @Cantidad, N' lo dejaría en ', @nuevoStock, N'.');
            THROW 52005, @mensaje, 1;
        END;

        IF @nuevoStock > 2147483647
        BEGIN
            SET @mensaje = CONCAT(N'El stock del producto ', @ProductoId, N' superaría el máximo permitido.');
            THROW 52006, @mensaje, 1;
        END;

        UPDATE dbo.Productos
        SET StockActual = CAST(@nuevoStock AS INT), FechaModificacion = SYSUTCDATETIME()
        WHERE Id = @ProductoId;

        INSERT dbo.MovimientosInventario (ProductoId, Tipo, Cantidad, StockAnterior, StockResultante, Motivo, Referencia, Usuario)
        VALUES (@ProductoId, @tipoNormalizado, @Cantidad, @stockAnterior, CAST(@nuevoStock AS INT), @Motivo, @Referencia, @Usuario);

        SET @MovimientoId = SCOPE_IDENTITY();
        SET @StockResultante = CAST(@nuevoStock AS INT);

        IF @abreTransaccion = 1
            COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @abreTransaccion = 1 AND @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        SET @MovimientoId = NULL;
        SET @StockResultante = NULL;
        THROW;
    END CATCH;
END;
GO
