-- Usuario de aplicación para la API REST: login y usuario InventarioApi, rol RolApiInventario.
--
-- La contraseña va en .env (APP_DB_PASSWORD), nunca en git. Llega
-- como variable sqlcmd $(APP_DB_PASSWORD): compose la pasa con -v y las pruebas en C# la sustituyen.
-- Si el login ya existe se le pone la contraseña de .env, así .env es la única fuente.
--
-- Decisión del dueño (2026-11-28, ver docs/brief.md): la API lee tablas y vistas, ejecuta
-- procedimientos, actualiza y borra. NO inserta directamente (no hay GRANT INSERT) ni cambia el
-- esquema. Las claves foráneas (ON DELETE NO ACTION) siguen impidiendo borrar una categoría con
-- productos o un producto con movimientos. Para permitir insertar, añadir:
--     GRANT INSERT ON SCHEMA::dbo TO RolApiInventario;
USE master;
GO

DECLARE @clave NVARCHAR(128) = N'$(APP_DB_PASSWORD)';
IF @clave = N'' OR LEFT(@clave, 2) = N'$' + N'('
    THROW 50190, 'Falta la variable APP_DB_PASSWORD (defínela en .env).', 1;

DECLARE @sql NVARCHAR(MAX);
IF SUSER_ID(N'InventarioApi') IS NULL
    SET @sql = N'CREATE LOGIN InventarioApi WITH PASSWORD = ' + QUOTENAME(@clave, '''')
             + N', DEFAULT_DATABASE = InventarioDB, CHECK_POLICY = ON;';
ELSE
    SET @sql = N'ALTER LOGIN InventarioApi WITH PASSWORD = ' + QUOTENAME(@clave, '''')
             + N', DEFAULT_DATABASE = InventarioDB, CHECK_POLICY = ON;';
EXEC sys.sp_executesql @sql;
GO

USE InventarioDB;
GO

IF DATABASE_PRINCIPAL_ID(N'InventarioApi') IS NULL
    CREATE USER InventarioApi FOR LOGIN InventarioApi WITH DEFAULT_SCHEMA = dbo;
ELSE
    ALTER USER InventarioApi WITH LOGIN = InventarioApi;
GO

IF DATABASE_PRINCIPAL_ID(N'RolApiInventario') IS NULL
    CREATE ROLE RolApiInventario AUTHORIZATION dbo;
GO

IF IS_ROLEMEMBER(N'RolApiInventario', N'InventarioApi') = 0
    ALTER ROLE RolApiInventario ADD MEMBER InventarioApi;
GO

-- Permisos a nivel de esquema: cubren también las vistas y procedimientos que agreguen otras
-- features (vw_StockActual, vw_Kardex, sp_RegistrarMovimiento) sin tocar este archivo.
GRANT SELECT ON SCHEMA::dbo TO RolApiInventario;
GRANT EXECUTE ON SCHEMA::dbo TO RolApiInventario;
GRANT DELETE ON SCHEMA::dbo TO RolApiInventario;
GRANT UPDATE ON SCHEMA::dbo TO RolApiInventario;
GO
