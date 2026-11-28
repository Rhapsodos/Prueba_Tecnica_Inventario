-- Movimientos de ejemplo: 27, sin duplicados tras correr los scripts dos veces, al menos uno por
-- producto, de los tres tipos (AJUSTE de ambos signos), y el stock final esperado.
USE InventarioDB;
GO

IF (SELECT COUNT(*) FROM dbo.MovimientosInventario WHERE Usuario = N'datos-ejemplo') <> 27
    THROW 50240, 'Se esperaban 27 movimientos de ejemplo (¿se duplicaron al repetir los scripts?).', 1;

IF (SELECT COUNT(DISTINCT Referencia) FROM dbo.MovimientosInventario WHERE Usuario = N'datos-ejemplo') <> 27
    THROW 50241, 'Las referencias de los movimientos de ejemplo deben ser únicas.', 1;

IF EXISTS (SELECT 1 FROM dbo.Productos AS p
           WHERE NOT EXISTS (SELECT 1 FROM dbo.MovimientosInventario AS m WHERE m.ProductoId = p.Id AND m.Tipo = N'ENTRADA'))
    THROW 50242, 'Cada producto de ejemplo debe tener una ENTRADA.', 1;

IF NOT EXISTS (SELECT 1 FROM dbo.MovimientosInventario WHERE Tipo = N'SALIDA')
   OR NOT EXISTS (SELECT 1 FROM dbo.MovimientosInventario WHERE Tipo = N'AJUSTE' AND Cantidad > 0)
   OR NOT EXISTS (SELECT 1 FROM dbo.MovimientosInventario WHERE Tipo = N'AJUSTE' AND Cantidad < 0)
    THROW 50243, 'Faltan movimientos de ejemplo de SALIDA o AJUSTE (positivo y negativo).', 1;

DECLARE @esperado TABLE (SKU NVARCHAR(50), Stock INT);
INSERT @esperado VALUES
    (N'ELE-001', 25), (N'ELE-002', 50), (N'ELE-003', 40), (N'ELE-004', 25),
    (N'PAP-001', 15), (N'PAP-002', 60), (N'PAP-003', 28), (N'PAP-004', 15),
    (N'LIM-001', 28), (N'LIM-002', 50), (N'LIM-003', 20), (N'LIM-004', 10),
    (N'HER-001', 12), (N'HER-002',  2), (N'HER-003', 20), (N'HER-004', 10),
    (N'ALI-001', 24), (N'ALI-002', 20), (N'ALI-003', 33), (N'ALI-004', 18);

IF EXISTS (SELECT 1 FROM @esperado AS e LEFT JOIN dbo.Productos AS p ON p.SKU = e.SKU
           WHERE p.StockActual IS NULL OR p.StockActual <> e.Stock)
    THROW 50244, 'El stock de los productos de ejemplo no es el esperado tras los movimientos de ejemplo.', 1;
GO
