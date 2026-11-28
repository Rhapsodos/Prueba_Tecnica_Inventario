-- Todo producto nuevo empieza con StockActual = 0 (decisión del dueño, 2026-11-28).
-- La API puede insertar productos (ver 190_UsuarioAplicacion.sql); si pudiera darles stock al
-- crearlos, ese stock no tendría movimientos detrás y el kárdex no cuadraría. El stock llega
-- después con una ENTRADA en sp_RegistrarMovimiento.
-- Es un trigger porque un CHECK no distingue INSERT de UPDATE (el stock sí cambia con movimientos).
-- Error 52010; el INSERT se revierte completo.
USE InventarioDB;
GO

CREATE OR ALTER TRIGGER dbo.TR_Productos_StockInicialCero
ON dbo.Productos
AFTER INSERT
AS
BEGIN
    SET NOCOUNT ON;

    IF EXISTS (SELECT 1 FROM inserted WHERE StockActual <> 0)
        THROW 52010, N'Un producto nuevo debe empezar con StockActual = 0. Registre su stock con una ENTRADA en sp_RegistrarMovimiento.', 1;
END;
GO
