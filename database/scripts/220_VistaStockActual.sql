-- vw_StockActual: stock por producto con su categoría y la marca de bajo stock mínimo.
-- Incluye productos activos e inactivos (columna Activo) para que la API filtre.
-- Decisión: BajoStockMinimo = 1 cuando StockActual < StockMinimo (por debajo del mínimo). Con <=,
-- todo producto con mínimo 0 y stock 0 quedaría marcado. Para cambiarlo, editar solo esta línea.
USE InventarioDB;
GO

CREATE OR ALTER VIEW dbo.vw_StockActual
AS
SELECT
    p.Id             AS ProductoId,
    p.SKU,
    p.Nombre         AS NombreProducto,
    p.CategoriaId,
    c.Nombre         AS NombreCategoria,
    p.PrecioUnitario,
    p.StockActual,
    p.StockMinimo,
    CAST(IIF(p.StockActual < p.StockMinimo, 1, 0) AS BIT) AS BajoStockMinimo,
    p.Activo
FROM dbo.Productos AS p
JOIN dbo.Categorias AS c ON c.Id = p.CategoriaId;
GO
