-- Datos de ejemplo: 5 categorías y 20 productos sin duplicados (los scripts corrieron dos veces),
-- todos activos, con stock 0 (lo ponen los movimientos) y con acentos/ñ intactos.
USE InventarioDB;
GO

DECLARE @categorias TABLE (Nombre NVARCHAR(100));
INSERT @categorias VALUES (N'Electrónica'), (N'Papelería'), (N'Limpieza'), (N'Herramientas'), (N'Alimentos');

IF (SELECT COUNT(*) FROM dbo.Categorias AS c JOIN @categorias AS e ON e.Nombre = c.Nombre) <> 5
    THROW 50140, 'Faltan categorías de ejemplo (se esperaban 5).', 1;

IF (SELECT COUNT(*) FROM dbo.Categorias) <> 5
    THROW 50141, 'Se esperaban exactamente 5 categorías (¿se duplicaron al repetir los scripts?).', 1;

IF (SELECT COUNT(*) FROM dbo.Productos) <> 20
    THROW 50142, 'Se esperaban exactamente 20 productos (¿se duplicaron al repetir los scripts?).', 1;

IF EXISTS (SELECT 1 FROM dbo.Categorias AS c WHERE NOT EXISTS (SELECT 1 FROM dbo.Productos AS p WHERE p.CategoriaId = c.Id))
    THROW 50143, 'Hay categorías de ejemplo sin productos.', 1;

IF EXISTS (SELECT 1 FROM dbo.Categorias WHERE Activo <> 1) OR EXISTS (SELECT 1 FROM dbo.Productos WHERE Activo <> 1)
    THROW 50144, 'Todos los datos de ejemplo deben estar activos.', 1;

-- Solo mientras no hay movimientos: movimientos-stock siembra entradas que suben el stock.
IF OBJECT_ID(N'dbo.MovimientosInventario', N'U') IS NULL
   AND EXISTS (SELECT 1 FROM dbo.Productos WHERE StockActual <> 0)
    THROW 50145, 'Sin movimientos, los productos de ejemplo deben tener StockActual = 0.', 1;

IF NOT EXISTS (SELECT 1 FROM dbo.Productos WHERE StockMinimo > 0)
    THROW 50146, 'Al menos un producto de ejemplo debe tener StockMinimo > 0.', 1;

IF EXISTS (SELECT 1 FROM dbo.Productos WHERE PrecioUnitario <= 0)
    THROW 50147, 'Los productos de ejemplo deben tener precio positivo.', 1;

-- Comparación binaria: la ñ y los acentos se leen tal cual se guardaron.
IF NOT EXISTS (SELECT 1 FROM dbo.Productos WHERE SKU = N'ALI-001' AND Nombre COLLATE Latin1_General_BIN2 = N'Piña en almíbar 800 g')
    THROW 50148, 'El nombre con ñ y acentos no se lee intacto.', 1;
GO
