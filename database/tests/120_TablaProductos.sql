-- Productos: columnas exactas, PK, UNIQUE, FK con NO ACTION, CHECKs, defaults e índices.
USE InventarioDB;
GO

IF OBJECT_ID(N'dbo.Productos', N'U') IS NULL
    THROW 50120, 'No existe la tabla dbo.Productos.', 1;

DECLARE @esperadas TABLE (Nombre SYSNAME, Tipo SYSNAME, Largo SMALLINT, Precision TINYINT, Escala TINYINT, Nulable BIT, Identidad BIT);
INSERT @esperadas VALUES
    (N'Id',                N'int',       4,    10, 0, 0, 1),
    (N'SKU',               N'nvarchar',  100,  0,  0, 0, 0),
    (N'Nombre',            N'nvarchar',  300,  0,  0, 0, 0),
    (N'Descripcion',       N'nvarchar',  2000, 0,  0, 1, 0),
    (N'CategoriaId',       N'int',       4,    10, 0, 0, 0),
    (N'PrecioUnitario',    N'decimal',   9,    18, 2, 0, 0),
    (N'StockActual',       N'int',       4,    10, 0, 0, 0),
    (N'StockMinimo',       N'int',       4,    10, 0, 0, 0),
    (N'Activo',            N'bit',       1,    1,  0, 0, 0),
    (N'FechaCreacion',     N'datetime2', 8,    27, 7, 0, 0),
    (N'FechaModificacion', N'datetime2', 8,    27, 7, 1, 0);

IF (SELECT COUNT(*) FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.Productos')) <> 11
    THROW 50121, 'Productos debe tener exactamente 11 columnas.', 1;

IF EXISTS (
    SELECT 1
    FROM @esperadas AS e
    LEFT JOIN sys.columns AS c
        ON c.object_id = OBJECT_ID(N'dbo.Productos') AND c.name = e.Nombre
    LEFT JOIN sys.types AS t ON t.user_type_id = c.user_type_id
    WHERE c.column_id IS NULL
       OR t.name <> e.Tipo
       OR c.max_length <> e.Largo
       OR c.precision <> e.Precision
       OR c.scale <> e.Escala
       OR c.is_nullable <> e.Nulable
       OR c.is_identity <> e.Identidad)
    THROW 50122, 'Alguna columna de Productos no coincide con el brief (tipo, largo, precisión, nulabilidad o identidad).', 1;

-- Claves PK y UNIQUE
IF NOT EXISTS (
    SELECT 1
    FROM sys.key_constraints AS k
    JOIN sys.index_columns AS ic ON ic.object_id = k.parent_object_id AND ic.index_id = k.unique_index_id
    JOIN sys.columns AS c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
    WHERE k.name = N'PK_Productos' AND k.type = 'PK' AND c.name = N'Id')
    THROW 50123, 'Falta PK_Productos sobre Id.', 1;

IF NOT EXISTS (
    SELECT 1
    FROM sys.key_constraints AS k
    JOIN sys.index_columns AS ic ON ic.object_id = k.parent_object_id AND ic.index_id = k.unique_index_id
    JOIN sys.columns AS c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
    WHERE k.name = N'UQ_Productos_SKU' AND k.type = 'UQ' AND c.name = N'SKU')
    THROW 50124, 'Falta UQ_Productos_SKU sobre SKU.', 1;

-- FK a Categorias(Id), sin borrado en cascada
IF NOT EXISTS (
    SELECT 1
    FROM sys.foreign_keys AS fk
    JOIN sys.foreign_key_columns AS fkc ON fkc.constraint_object_id = fk.object_id
    WHERE fk.name = N'FK_Productos_Categorias'
      AND fk.parent_object_id = OBJECT_ID(N'dbo.Productos')
      AND fk.referenced_object_id = OBJECT_ID(N'dbo.Categorias')
      AND COL_NAME(fkc.parent_object_id, fkc.parent_column_id) = N'CategoriaId'
      AND COL_NAME(fkc.referenced_object_id, fkc.referenced_column_id) = N'Id'
      AND fk.delete_referential_action_desc = N'NO_ACTION')
    THROW 50125, 'Falta FK_Productos_Categorias (CategoriaId -> Categorias.Id, ON DELETE NO ACTION).', 1;

-- CHECKs
IF (SELECT COUNT(*)
    FROM sys.check_constraints
    WHERE parent_object_id = OBJECT_ID(N'dbo.Productos')
      AND ((name = N'CK_Productos_PrecioUnitario' AND definition = N'([PrecioUnitario]>=(0))')
        OR (name = N'CK_Productos_StockActual'    AND definition = N'([StockActual]>=(0))')
        OR (name = N'CK_Productos_StockMinimo'    AND definition = N'([StockMinimo]>=(0))'))) <> 3
    THROW 50126, 'Faltan los CHECK >= 0 de PrecioUnitario, StockActual o StockMinimo.', 1;

-- Defaults
IF (SELECT COUNT(*)
    FROM sys.default_constraints
    WHERE parent_object_id = OBJECT_ID(N'dbo.Productos')
      AND ((name = N'DF_Productos_StockActual'   AND definition = N'((0))')
        OR (name = N'DF_Productos_StockMinimo'   AND definition = N'((0))')
        OR (name = N'DF_Productos_Activo'        AND definition = N'((1))')
        OR (name = N'DF_Productos_FechaCreacion' AND definition = N'(sysutcdatetime())'))) <> 4
    THROW 50127, 'Faltan defaults de Productos (StockActual, StockMinimo, Activo o FechaCreacion).', 1;

-- Índices
IF NOT EXISTS (
    SELECT 1
    FROM sys.indexes AS i
    JOIN sys.index_columns AS ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id AND ic.key_ordinal = 1
    WHERE i.object_id = OBJECT_ID(N'dbo.Productos') AND i.name = N'IX_Productos_Nombre'
      AND COL_NAME(ic.object_id, ic.column_id) = N'Nombre')
    THROW 50128, 'Falta el índice IX_Productos_Nombre sobre Nombre.', 1;

IF NOT EXISTS (
    SELECT 1
    FROM sys.indexes AS i
    JOIN sys.index_columns AS ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id AND ic.key_ordinal = 1
    WHERE i.object_id = OBJECT_ID(N'dbo.Productos') AND i.name = N'IX_Productos_CategoriaId'
      AND COL_NAME(ic.object_id, ic.column_id) = N'CategoriaId')
    THROW 50129, 'Falta el índice IX_Productos_CategoriaId sobre CategoriaId.', 1;
GO
