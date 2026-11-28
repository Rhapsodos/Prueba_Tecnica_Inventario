-- Usuario de aplicación para la API REST: login y usuario InventarioApi, rol RolApiInventario.
--
-- Decisión del dueño (brief): la contraseña va en .env (APP_DB_PASSWORD), nunca en git. Llega
-- como variable sqlcmd $(APP_DB_PASSWORD): compose la pasa con -v y las pruebas en C# la sustituyen.
-- Si el login ya existe se le pone la contraseña de .env, así .env es la única fuente.
--
-- Decisión del dueño (pendiente; respuesta asumida): la API lee tablas y vistas y ejecuta
-- procedimientos, pero NO borra (DENY DELETE) y tampoco inserta ni actualiza directamente;
-- cambia datos solo mediante procedimientos almacenados. Para permitir escribir en el catálogo,
-- añadir aquí: GRANT INSERT, UPDATE ON SCHEMA::dbo TO RolApiInventario;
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
DENY DELETE ON SCHEMA::dbo TO RolApiInventario;
GO
