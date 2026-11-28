-- Movimientos de ejemplo: una ENTRADA de inventario inicial por producto, algunas SALIDAs y dos
-- AJUSTEs (uno resta, otro suma). Se registran con sp_RegistrarMovimiento, así el stock y el kárdex
-- cuadran por construcción. Cada uno se registra solo si su Referencia (EJEMPLO-NNN, usuario
-- 'datos-ejemplo') no existe: volver a correrlo no duplica nada.
-- Quedan bajo su mínimo: PAP-001, LIM-004, HER-002 y ALI-002 (para que vw_StockActual lo marque).
USE InventarioDB;
GO

SET NOCOUNT ON;

DECLARE @semilla TABLE (Orden INT PRIMARY KEY, SKU NVARCHAR(50), Tipo NVARCHAR(10), Cantidad INT, Motivo NVARCHAR(250));
INSERT @semilla (Orden, SKU, Tipo, Cantidad, Motivo) VALUES
    ( 1, N'ELE-001', N'ENTRADA',  30, N'Inventario inicial'),
    ( 2, N'ELE-002', N'ENTRADA',  50, N'Inventario inicial'),
    ( 3, N'ELE-003', N'ENTRADA',  40, N'Inventario inicial'),
    ( 4, N'ELE-004', N'ENTRADA',  25, N'Inventario inicial'),
    ( 5, N'PAP-001', N'ENTRADA', 100, N'Inventario inicial'),
    ( 6, N'PAP-002', N'ENTRADA',  60, N'Inventario inicial'),
    ( 7, N'PAP-003', N'ENTRADA',  30, N'Inventario inicial'),
    ( 8, N'PAP-004', N'ENTRADA',  15, N'Inventario inicial'),
    ( 9, N'LIM-001', N'ENTRADA',  40, N'Inventario inicial'),
    (10, N'LIM-002', N'ENTRADA',  50, N'Inventario inicial'),
    (11, N'LIM-003', N'ENTRADA',  20, N'Inventario inicial'),
    (12, N'LIM-004', N'ENTRADA',  10, N'Inventario inicial'),
    (13, N'HER-001', N'ENTRADA',  12, N'Inventario inicial'),
    (14, N'HER-002', N'ENTRADA',   8, N'Inventario inicial'),
    (15, N'HER-003', N'ENTRADA',  20, N'Inventario inicial'),
    (16, N'HER-004', N'ENTRADA',  10, N'Inventario inicial'),
    (17, N'ALI-001', N'ENTRADA',  24, N'Inventario inicial'),
    (18, N'ALI-002', N'ENTRADA',  80, N'Inventario inicial'),
    (19, N'ALI-003', N'ENTRADA',  30, N'Inventario inicial'),
    (20, N'ALI-004', N'ENTRADA',  18, N'Inventario inicial'),
    (21, N'ELE-001', N'SALIDA',    5, N'Venta de mostrador'),
    (22, N'PAP-001', N'SALIDA',   85, N'Pedido de oficina'),
    (23, N'LIM-001', N'SALIDA',   12, N'Consumo interno'),
    (24, N'ALI-002', N'SALIDA',   60, N'Pedido de cliente'),
    (25, N'HER-002', N'SALIDA',    6, N'Venta de mostrador'),
    (26, N'PAP-003', N'AJUSTE',   -2, N'Merma: paquetes dañados'),
    (27, N'ALI-003', N'AJUSTE',    3, N'Conteo físico');

DECLARE @orden INT = 0, @productoId INT, @tipo NVARCHAR(10), @cantidad INT, @motivo NVARCHAR(250), @referencia NVARCHAR(100);

WHILE 1 = 1
BEGIN
    SELECT TOP (1)
        @orden = s.Orden, @productoId = p.Id, @tipo = s.Tipo, @cantidad = s.Cantidad, @motivo = s.Motivo,
        @referencia = CONCAT(N'EJEMPLO-', FORMAT(s.Orden, '000'))
    FROM @semilla AS s
    JOIN dbo.Productos AS p ON p.SKU = s.SKU
    WHERE s.Orden > @orden
    ORDER BY s.Orden;

    IF @@ROWCOUNT = 0
        BREAK;

    IF NOT EXISTS (SELECT 1 FROM dbo.MovimientosInventario WHERE Referencia = @referencia AND Usuario = N'datos-ejemplo')
        EXEC dbo.sp_RegistrarMovimiento
            @ProductoId = @productoId, @Tipo = @tipo, @Cantidad = @cantidad,
            @Motivo = @motivo, @Referencia = @referencia, @Usuario = N'datos-ejemplo';
END;
GO
