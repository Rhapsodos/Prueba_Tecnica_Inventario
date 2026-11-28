-- Usuario de aplicación para la API REST: login y usuario InventarioApi, rol RolApiInventario.
--
-- Decisión del dueño (brief): la contraseña va en .env (APP_DB_PASSWORD), nunca en git. Llega
-- como variable sqlcmd $(APP_DB_PASSWORD): compose la pasa con -v y las pruebas en C# la sustituyen.
-- Si el login ya existe se le pone la contraseña de .env, así .env es la única fuente.
--
-- Decisión del dueño (2026-11-28, ver docs/brief.md): la API lee tablas y vistas, ejecuta
-- procedimientos e INSERTA y ACTUALIZA el catálogo (Categorias y Productos). NO borra
-- (DENY DELETE: se desactiva con Activo = 0) ni cambia el esquema.
-- Productos.StockActual queda fuera del UPDATE y MovimientosInventario sin INSERT/UPDATE: el
-- stock solo cambia con sp_RegistrarMovimiento, así el kárdex siempre cuadra.
-- Los permisos de escritura están al final de este archivo.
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

-- Escritura del catálogo (decisión del dueño). UPDATE por columnas: StockActual, Id y
-- FechaCreacion no se pueden cambiar directamente.
GRANT INSERT ON dbo.Categorias TO RolApiInventario;
GRANT UPDATE (Nombre, Descripcion, Activo, FechaModificacion) ON dbo.Categorias TO RolApiInventario;
GRANT INSERT ON dbo.Productos TO RolApiInventario;
GRANT UPDATE (SKU, Nombre, Descripcion, CategoriaId, PrecioUnitario, StockMinimo, Activo, FechaModificacion)
    ON dbo.Productos TO RolApiInventario;
GO
