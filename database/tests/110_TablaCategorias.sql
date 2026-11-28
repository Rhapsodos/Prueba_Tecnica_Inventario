-- Categorias: columnas exactas (tipo, longitud en bytes, nulabilidad, identidad), PK, UNIQUE y defaults.
USE InventarioDB;
GO

IF OBJECT_ID(N'dbo.Categorias', N'U') IS NULL
    THROW 50110, 'No existe la tabla dbo.Categorias.', 1;

DECLARE @esperadas TABLE (Nombre SYSNAME, Tipo SYSNAME, Largo SMALLINT, Nulable BIT, Identidad BIT);
INSERT @esperadas VALUES
    (N'Id',                N'int',       4,    0, 1),
    (N'Nombre',            N'nvarchar',  200,  0, 0),
    (N'Descripcion',       N'nvarchar',  1000, 1, 0),
    (N'Activo',            N'bit',       1,    0, 0),
    (N'FechaCreacion',     N'datetime2', 8,    0, 0),
    (N'FechaModificacion', N'datetime2', 8,    1, 0);

IF (SELECT COUNT(*) FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.Categorias')) <> 6
    THROW 50111, 'Categorias debe tener exactamente 6 columnas.', 1;

IF EXISTS (
    SELECT 1
    FROM @esperadas AS e
    LEFT JOIN sys.columns AS c
        ON c.object_id = OBJECT_ID(N'dbo.Categorias') AND c.name = e.Nombre
    LEFT JOIN sys.types AS t ON t.user_type_id = c.user_type_id
    WHERE c.column_id IS NULL
       OR t.name <> e.Tipo
       OR c.max_length <> e.Largo
       OR c.is_nullable <> e.Nulable
       OR c.is_identity <> e.Identidad)
    THROW 50112, 'Alguna columna de Categorias no coincide con el brief (tipo, largo, nulabilidad o identidad).', 1;

IF NOT EXISTS (
    SELECT 1
    FROM sys.key_constraints AS k
    JOIN sys.index_columns AS ic ON ic.object_id = k.parent_object_id AND ic.index_id = k.unique_index_id
    JOIN sys.columns AS c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
    WHERE k.name = N'PK_Categorias' AND k.type = 'PK' AND c.name = N'Id')
    THROW 50113, 'Falta PK_Categorias sobre Id.', 1;

IF NOT EXISTS (
    SELECT 1
    FROM sys.key_constraints AS k
    JOIN sys.index_columns AS ic ON ic.object_id = k.parent_object_id AND ic.index_id = k.unique_index_id
    JOIN sys.columns AS c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
    WHERE k.name = N'UQ_Categorias_Nombre' AND k.type = 'UQ' AND c.name = N'Nombre')
    THROW 50114, 'Falta UQ_Categorias_Nombre sobre Nombre.', 1;

IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF_Categorias_Activo' AND definition = N'((1))')
    THROW 50115, 'Falta DF_Categorias_Activo = 1.', 1;

IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF_Categorias_FechaCreacion' AND definition = N'(sysutcdatetime())')
    THROW 50116, 'Falta DF_Categorias_FechaCreacion = SYSUTCDATETIME().', 1;
GO
