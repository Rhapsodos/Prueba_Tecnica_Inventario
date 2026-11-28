-- Usuario de aplicación InventarioApi: existe, es miembro de RolApiInventario y sus permisos
-- (decisión del dueño, ver 190_UsuarioAplicacion.sql) son leer, ejecutar, insertar y actualizar
-- el catálogo salvo StockActual; sin borrar ni cambiar el esquema.
USE InventarioDB;
GO

IF SUSER_ID(N'InventarioApi') IS NULL
    THROW 50150, 'No existe el login InventarioApi.', 1;

IF DATABASE_PRINCIPAL_ID(N'InventarioApi') IS NULL
    THROW 50151, 'No existe el usuario InventarioApi en InventarioDB.', 1;

IF ISNULL(IS_ROLEMEMBER(N'RolApiInventario', N'InventarioApi'), 0) <> 1
    THROW 50152, 'InventarioApi no es miembro de RolApiInventario.', 1;

DECLARE @fallos NVARCHAR(2000) = N'';

EXECUTE AS USER = N'InventarioApi';

IF HAS_PERMS_BY_NAME(N'dbo.Productos', N'OBJECT', N'SELECT') <> 1      SET @fallos += N'SELECT Productos; ';
IF HAS_PERMS_BY_NAME(N'dbo.Categorias', N'OBJECT', N'SELECT') <> 1     SET @fallos += N'SELECT Categorias; ';
IF HAS_PERMS_BY_NAME(N'dbo', N'SCHEMA', N'SELECT') <> 1                SET @fallos += N'SELECT esquema; ';
IF HAS_PERMS_BY_NAME(N'dbo', N'SCHEMA', N'EXECUTE') <> 1               SET @fallos += N'EXECUTE esquema; ';
IF HAS_PERMS_BY_NAME(N'dbo.Productos', N'OBJECT', N'DELETE') <> 0      SET @fallos += N'puede DELETE Productos; ';
IF HAS_PERMS_BY_NAME(N'dbo.Categorias', N'OBJECT', N'DELETE') <> 0     SET @fallos += N'puede DELETE Categorias; ';
IF HAS_PERMS_BY_NAME(N'dbo.Productos', N'OBJECT', N'INSERT') <> 1      SET @fallos += N'no puede INSERT Productos; ';
IF HAS_PERMS_BY_NAME(N'dbo.Categorias', N'OBJECT', N'INSERT') <> 1     SET @fallos += N'no puede INSERT Categorias; ';

-- UPDATE por columna: todo lo editable del catálogo sí; StockActual, Id y FechaCreacion no.
DECLARE @columnas TABLE (Tabla SYSNAME, Columna SYSNAME, Permitido BIT);
INSERT @columnas VALUES
    (N'dbo.Categorias', N'Nombre', 1), (N'dbo.Categorias', N'Descripcion', 1), (N'dbo.Categorias', N'Activo', 1),
    (N'dbo.Categorias', N'FechaModificacion', 1), (N'dbo.Categorias', N'FechaCreacion', 0), (N'dbo.Categorias', N'Id', 0),
    (N'dbo.Productos', N'SKU', 1), (N'dbo.Productos', N'Nombre', 1), (N'dbo.Productos', N'Descripcion', 1),
    (N'dbo.Productos', N'CategoriaId', 1), (N'dbo.Productos', N'PrecioUnitario', 1), (N'dbo.Productos', N'StockMinimo', 1),
    (N'dbo.Productos', N'Activo', 1), (N'dbo.Productos', N'FechaModificacion', 1),
    (N'dbo.Productos', N'StockActual', 0), (N'dbo.Productos', N'FechaCreacion', 0), (N'dbo.Productos', N'Id', 0);
SELECT @fallos += CONCAT(IIF(Permitido = 1, N'no puede', N'puede'), N' UPDATE ', Tabla, N'.', Columna, N'; ')
FROM @columnas
WHERE HAS_PERMS_BY_NAME(Tabla, N'OBJECT', N'UPDATE', Columna, N'COLUMN') <> Permitido;

-- Los movimientos solo se escriben con sp_RegistrarMovimiento (si ya existe la tabla).
IF OBJECT_ID(N'dbo.MovimientosInventario', N'U') IS NOT NULL
   AND (HAS_PERMS_BY_NAME(N'dbo.MovimientosInventario', N'OBJECT', N'INSERT') <> 0
     OR HAS_PERMS_BY_NAME(N'dbo.MovimientosInventario', N'OBJECT', N'UPDATE') <> 0)
    SET @fallos += N'puede escribir MovimientosInventario directamente; ';
IF HAS_PERMS_BY_NAME(N'dbo', N'SCHEMA', N'ALTER') <> 0                 SET @fallos += N'puede ALTER esquema; ';
IF HAS_PERMS_BY_NAME(N'InventarioDB', N'DATABASE', N'CREATE TABLE') <> 0 SET @fallos += N'puede CREATE TABLE; ';

REVERT;

IF @fallos <> N''
BEGIN
    SET @fallos = N'Permisos incorrectos de InventarioApi: ' + @fallos;
    THROW 50153, @fallos, 1;
END;
GO
