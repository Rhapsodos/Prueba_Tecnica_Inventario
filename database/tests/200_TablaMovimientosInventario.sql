-- MovimientosInventario: columnas exactas, PK, FK, CHECKs, default e índice (ProductoId, Fecha);
-- y las restricciones rechazan filas inválidas (dentro de una transacción que se revierte).
USE InventarioDB;
GO

IF OBJECT_ID(N'dbo.MovimientosInventario', N'U') IS NULL
    THROW 50200, 'No existe la tabla dbo.MovimientosInventario.', 1;

DECLARE @esperadas TABLE (Nombre SYSNAME, Tipo SYSNAME, Largo SMALLINT, Nulable BIT, Identidad BIT);
INSERT @esperadas VALUES
    (N'Id',              N'bigint',    8,   0, 1),
    (N'ProductoId',      N'int',       4,   0, 0),
    (N'Tipo',            N'nvarchar',  20,  0, 0),
    (N'Cantidad',        N'int',       4,   0, 0),
    (N'StockAnterior',   N'int',       4,   0, 0),
    (N'StockResultante', N'int',       4,   0, 0),
    (N'Motivo',          N'nvarchar',  500, 1, 0),
    (N'Referencia',      N'nvarchar',  200, 1, 0),
    (N'Usuario',         N'nvarchar',  200, 1, 0),
    (N'Fecha',           N'datetime2', 8,   0, 0);

IF (SELECT COUNT(*) FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.MovimientosInventario')) <> 10
    THROW 50201, 'MovimientosInventario debe tener exactamente 10 columnas.', 1;

IF EXISTS (
    SELECT 1
    FROM @esperadas AS e
    LEFT JOIN sys.columns AS c
        ON c.object_id = OBJECT_ID(N'dbo.MovimientosInventario') AND c.name = e.Nombre
    LEFT JOIN sys.types AS t ON t.user_type_id = c.user_type_id
    WHERE c.column_id IS NULL
       OR t.name <> e.Tipo
       OR c.max_length <> e.Largo
       OR c.is_nullable <> e.Nulable
       OR c.is_identity <> e.Identidad)
    THROW 50202, 'Alguna columna de MovimientosInventario no coincide con el brief.', 1;

IF NOT EXISTS (
    SELECT 1
    FROM sys.key_constraints AS k
    JOIN sys.index_columns AS ic ON ic.object_id = k.parent_object_id AND ic.index_id = k.unique_index_id
    WHERE k.name = N'PK_MovimientosInventario' AND k.type = 'PK'
      AND COL_NAME(ic.object_id, ic.column_id) = N'Id')
    THROW 50203, 'Falta PK_MovimientosInventario sobre Id.', 1;

IF NOT EXISTS (
    SELECT 1
    FROM sys.foreign_keys AS fk
    JOIN sys.foreign_key_columns AS fkc ON fkc.constraint_object_id = fk.object_id
    WHERE fk.name = N'FK_MovimientosInventario_Productos'
      AND fk.referenced_object_id = OBJECT_ID(N'dbo.Productos')
      AND COL_NAME(fkc.parent_object_id, fkc.parent_column_id) = N'ProductoId'
      AND COL_NAME(fkc.referenced_object_id, fkc.referenced_column_id) = N'Id'
      AND fk.delete_referential_action_desc = N'NO_ACTION')
    THROW 50204, 'Falta FK_MovimientosInventario_Productos (ProductoId -> Productos.Id, NO ACTION).', 1;

IF (SELECT COUNT(*) FROM sys.check_constraints
    WHERE parent_object_id = OBJECT_ID(N'dbo.MovimientosInventario')
      AND name IN (N'CK_MovimientosInventario_Tipo', N'CK_MovimientosInventario_Cantidad',
                   N'CK_MovimientosInventario_StockResultante', N'CK_MovimientosInventario_Cuadre')) <> 4
    THROW 50205, 'Faltan CHECKs de MovimientosInventario.', 1;

IF NOT EXISTS (SELECT 1 FROM sys.default_constraints
               WHERE name = N'DF_MovimientosInventario_Fecha' AND definition = N'(sysutcdatetime())')
    THROW 50206, 'Falta DF_MovimientosInventario_Fecha = SYSUTCDATETIME().', 1;

IF (SELECT STRING_AGG(COL_NAME(ic.object_id, ic.column_id), N',') WITHIN GROUP (ORDER BY ic.key_ordinal)
    FROM sys.indexes AS i
    JOIN sys.index_columns AS ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id AND ic.key_ordinal > 0
    WHERE i.object_id = OBJECT_ID(N'dbo.MovimientosInventario')
      AND i.name = N'IX_MovimientosInventario_ProductoId_Fecha') IS DISTINCT FROM N'ProductoId,Fecha'
    THROW 50207, 'Falta el índice IX_MovimientosInventario_ProductoId_Fecha sobre (ProductoId, Fecha).', 1;
GO

-- Filas inválidas insertadas a mano (sin el procedimiento) son rechazadas con 547.
SET XACT_ABORT OFF;
SET NOCOUNT ON;

DECLARE @fallos TABLE (Caso NVARCHAR(200), Obtenido INT NULL);
DECLARE @err INT, @p INT = (SELECT TOP (1) Id FROM dbo.Productos ORDER BY Id);
DECLARE @casos TABLE (Caso NVARCHAR(200), ProductoId INT, Tipo NVARCHAR(10), Cantidad INT, Anterior INT, Resultante INT);
INSERT @casos VALUES
    (N'Tipo desconocido',               @p,  N'TRASPASO', 1,  5, 6),
    (N'Tipo en minúsculas',             @p,  N'entrada',  1,  5, 6),
    (N'ENTRADA con cantidad 0',         @p,  N'ENTRADA',  0,  5, 5),
    (N'SALIDA con cantidad negativa',   @p,  N'SALIDA',   -1, 5, 6),
    (N'AJUSTE con cantidad 0',          @p,  N'AJUSTE',   0,  5, 5),
    (N'StockResultante negativo',       @p,  N'SALIDA',   6,  5, -1),
    (N'No cuadra (ENTRADA)',            @p,  N'ENTRADA',  3,  5, 9),
    (N'No cuadra (SALIDA)',             @p,  N'SALIDA',   3,  5, 8),
    (N'Producto inexistente',           -1,  N'ENTRADA',  1,  0, 1);

DECLARE @caso NVARCHAR(200), @pid INT, @tipo NVARCHAR(10), @cant INT, @ant INT, @res INT;
DECLARE casos CURSOR LOCAL FAST_FORWARD FOR SELECT Caso, ProductoId, Tipo, Cantidad, Anterior, Resultante FROM @casos;
OPEN casos;
FETCH NEXT FROM casos INTO @caso, @pid, @tipo, @cant, @ant, @res;

BEGIN TRANSACTION;
WHILE @@FETCH_STATUS = 0
BEGIN
    SET @err = NULL;
    BEGIN TRY
        INSERT dbo.MovimientosInventario (ProductoId, Tipo, Cantidad, StockAnterior, StockResultante)
        VALUES (@pid, @tipo, @cant, @ant, @res);
    END TRY
    BEGIN CATCH
        SET @err = ERROR_NUMBER();
    END CATCH;
    IF ISNULL(@err, 0) <> 547
        INSERT @fallos VALUES (@caso, @err);
    FETCH NEXT FROM casos INTO @caso, @pid, @tipo, @cant, @ant, @res;
END;

-- Filas válidas sí entran (AJUSTE negativo y positivo).
BEGIN TRY
    INSERT dbo.MovimientosInventario (ProductoId, Tipo, Cantidad, StockAnterior, StockResultante)
    VALUES (@p, N'AJUSTE', -2, 5, 3), (@p, N'AJUSTE', 2, 3, 5), (@p, N'SALIDA', 5, 5, 0);
END TRY
BEGIN CATCH
    INSERT @fallos VALUES (N'Filas válidas rechazadas', ERROR_NUMBER());
END CATCH;

IF XACT_STATE() <> 0
    ROLLBACK TRANSACTION;
CLOSE casos;
DEALLOCATE casos;

IF EXISTS (SELECT 1 FROM @fallos)
BEGIN
    DECLARE @mensaje NVARCHAR(2048) = N'Restricciones de MovimientosInventario que no se comportan como se esperaba: '
        + (SELECT STRING_AGG(Caso + N' (error ' + ISNULL(CAST(Obtenido AS NVARCHAR(10)), N'ninguno') + N')', N'; ') FROM @fallos);
    THROW 50208, @mensaje, 1;
END;
GO
