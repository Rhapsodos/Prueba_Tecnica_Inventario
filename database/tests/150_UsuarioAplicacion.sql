-- Usuario de aplicación InventarioApi: existe, es miembro de RolApiInventario y sus permisos
-- (decisión del dueño, ver 190_UsuarioAplicacion.sql) son leer, ejecutar, actualizar y borrar,
-- sin insertar directamente ni cambiar el esquema.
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
IF HAS_PERMS_BY_NAME(N'dbo.Productos', N'OBJECT', N'DELETE') <> 1      SET @fallos += N'no puede DELETE Productos; ';
IF HAS_PERMS_BY_NAME(N'dbo.Categorias', N'OBJECT', N'DELETE') <> 1     SET @fallos += N'no puede DELETE Categorias; ';
IF HAS_PERMS_BY_NAME(N'dbo.Productos', N'OBJECT', N'UPDATE') <> 1      SET @fallos += N'no puede UPDATE Productos; ';
IF HAS_PERMS_BY_NAME(N'dbo.Categorias', N'OBJECT', N'UPDATE') <> 1     SET @fallos += N'no puede UPDATE Categorias; ';
IF HAS_PERMS_BY_NAME(N'dbo.Productos', N'OBJECT', N'INSERT') <> 0      SET @fallos += N'puede INSERT Productos; ';
IF HAS_PERMS_BY_NAME(N'dbo.Categorias', N'OBJECT', N'INSERT') <> 0     SET @fallos += N'puede INSERT Categorias; ';
IF HAS_PERMS_BY_NAME(N'dbo', N'SCHEMA', N'ALTER') <> 0                 SET @fallos += N'puede ALTER esquema; ';
IF HAS_PERMS_BY_NAME(N'InventarioDB', N'DATABASE', N'CREATE TABLE') <> 0 SET @fallos += N'puede CREATE TABLE; ';

REVERT;

IF @fallos <> N''
BEGIN
    SET @fallos = N'Permisos incorrectos de InventarioApi: ' + @fallos;
    THROW 50153, @fallos, 1;
END;
GO
