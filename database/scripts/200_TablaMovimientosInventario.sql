-- Tabla MovimientosInventario: cada cambio de stock es una fila. Solo la escribe sp_RegistrarMovimiento.
-- Decisiones del dueño (brief, respuestas asumidas):
--   - Cantidades enteras (unidades): Cantidad INT.
--   - AJUSTE suma o resta la cantidad (positiva o negativa, nunca 0), sin dejar el stock negativo.
--   - Usuario es texto opcional que llena la API; no hay tabla de usuarios.
-- CK_MovimientosInventario_Cuadre (extra al brief) obliga a que StockResultante = StockAnterior ± Cantidad,
-- para que el kárdex siempre cuadre.
USE InventarioDB;
GO

IF OBJECT_ID(N'dbo.MovimientosInventario', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.MovimientosInventario
    (
        Id              BIGINT         IDENTITY(1, 1) NOT NULL,
        ProductoId      INT            NOT NULL,
        Tipo            NVARCHAR(10)   NOT NULL,
        Cantidad        INT            NOT NULL,
        StockAnterior   INT            NOT NULL,
        StockResultante INT            NOT NULL,
        Motivo          NVARCHAR(250)  NULL,
        Referencia      NVARCHAR(100)  NULL,
        Usuario         NVARCHAR(100)  NULL,
        Fecha           DATETIME2      NOT NULL CONSTRAINT DF_MovimientosInventario_Fecha DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_MovimientosInventario PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_MovimientosInventario_Productos FOREIGN KEY (ProductoId)
            REFERENCES dbo.Productos (Id) ON DELETE NO ACTION,
        -- Comparación binaria: solo mayúsculas (la collation de la base no distingue mayúsculas).
        CONSTRAINT CK_MovimientosInventario_Tipo
            CHECK (Tipo COLLATE Latin1_General_BIN2 IN (N'ENTRADA', N'SALIDA', N'AJUSTE')),
        CONSTRAINT CK_MovimientosInventario_Cantidad
            CHECK ((Tipo IN (N'ENTRADA', N'SALIDA') AND Cantidad > 0) OR (Tipo = N'AJUSTE' AND Cantidad <> 0)),
        CONSTRAINT CK_MovimientosInventario_StockResultante CHECK (StockResultante >= 0),
        CONSTRAINT CK_MovimientosInventario_Cuadre
            CHECK (StockResultante = StockAnterior + CASE WHEN Tipo = N'SALIDA' THEN -Cantidad ELSE Cantidad END)
    );
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_MovimientosInventario_ProductoId_Fecha'
               AND object_id = OBJECT_ID(N'dbo.MovimientosInventario'))
    CREATE NONCLUSTERED INDEX IX_MovimientosInventario_ProductoId_Fecha
        ON dbo.MovimientosInventario (ProductoId, Fecha);
GO
