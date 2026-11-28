-- vw_Kardex: historial cronológico de movimientos por producto.
-- Una vista no puede tener ORDER BY: Secuencia numera 1, 2, 3... por producto en orden cronológico
-- (Fecha y luego MovimientoId); la API ordena por ProductoId, Secuencia.
-- Variacion es la cantidad con signo: negativa en SALIDA, la de AJUSTE tal cual, positiva en ENTRADA.
USE InventarioDB;
GO

CREATE OR ALTER VIEW dbo.vw_Kardex
AS
SELECT
    m.ProductoId,
    p.SKU,
    p.Nombre AS NombreProducto,
    ROW_NUMBER() OVER (PARTITION BY m.ProductoId ORDER BY m.Fecha, m.Id) AS Secuencia,
    m.Id     AS MovimientoId,
    m.Fecha,
    m.Tipo,
    m.Cantidad,
    IIF(m.Tipo = N'SALIDA', -m.Cantidad, m.Cantidad) AS Variacion,
    m.StockAnterior,
    m.StockResultante,
    m.Motivo,
    m.Referencia,
    m.Usuario
FROM dbo.MovimientosInventario AS m
JOIN dbo.Productos AS p ON p.Id = m.ProductoId;
GO
