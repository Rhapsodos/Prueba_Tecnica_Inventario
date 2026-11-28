-- Tabla Categorias. Restricciones con nombre explícito para que pruebas y migraciones las encuentren.
-- FechaModificacion queda NULL al insertar: la llena quien actualiza la fila (no hay trigger).
USE InventarioDB;
GO

IF OBJECT_ID(N'dbo.Categorias', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Categorias
    (
        Id                INT            IDENTITY(1, 1) NOT NULL,
        Nombre            NVARCHAR(100)  NOT NULL,
        Descripcion       NVARCHAR(500)  NULL,
        Activo            BIT            NOT NULL CONSTRAINT DF_Categorias_Activo DEFAULT (1),
        FechaCreacion     DATETIME2      NOT NULL CONSTRAINT DF_Categorias_FechaCreacion DEFAULT (SYSUTCDATETIME()),
        FechaModificacion DATETIME2      NULL,
        CONSTRAINT PK_Categorias PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT UQ_Categorias_Nombre UNIQUE (Nombre)
    );
END;
GO
