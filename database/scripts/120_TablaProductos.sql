-- Tabla Productos y sus índices.
-- Decisión del dueño (brief): no se borran productos ni categorías físicamente; se desactivan con
-- Activo = 0. Por eso FK_Productos_Categorias es ON DELETE NO ACTION: impide borrar una categoría
-- que tiene productos.
USE InventarioDB;
GO

IF OBJECT_ID(N'dbo.Productos', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Productos
    (
        Id                INT             IDENTITY(1, 1) NOT NULL,
        SKU               NVARCHAR(50)    NOT NULL,
        Nombre            NVARCHAR(150)   NOT NULL,
        Descripcion       NVARCHAR(1000)  NULL,
        CategoriaId       INT             NOT NULL,
        PrecioUnitario    DECIMAL(18, 2)  NOT NULL,
        StockActual       INT             NOT NULL CONSTRAINT DF_Productos_StockActual DEFAULT (0),
        StockMinimo       INT             NOT NULL CONSTRAINT DF_Productos_StockMinimo DEFAULT (0),
        Activo            BIT             NOT NULL CONSTRAINT DF_Productos_Activo DEFAULT (1),
        FechaCreacion     DATETIME2       NOT NULL CONSTRAINT DF_Productos_FechaCreacion DEFAULT (SYSUTCDATETIME()),
        FechaModificacion DATETIME2       NULL,
        CONSTRAINT PK_Productos PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT UQ_Productos_SKU UNIQUE (SKU),
        CONSTRAINT FK_Productos_Categorias FOREIGN KEY (CategoriaId)
            REFERENCES dbo.Categorias (Id) ON DELETE NO ACTION,
        CONSTRAINT CK_Productos_PrecioUnitario CHECK (PrecioUnitario >= 0),
        CONSTRAINT CK_Productos_StockActual CHECK (StockActual >= 0),
        CONSTRAINT CK_Productos_StockMinimo CHECK (StockMinimo >= 0)
    );
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Productos_Nombre' AND object_id = OBJECT_ID(N'dbo.Productos'))
    CREATE NONCLUSTERED INDEX IX_Productos_Nombre ON dbo.Productos (Nombre);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Productos_CategoriaId' AND object_id = OBJECT_ID(N'dbo.Productos'))
    CREATE NONCLUSTERED INDEX IX_Productos_CategoriaId ON dbo.Productos (CategoriaId);
GO
