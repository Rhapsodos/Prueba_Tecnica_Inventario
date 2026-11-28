-- Datos de ejemplo: 20 productos (4 por categoría), ficticios; los precios son solo ilustrativos.
-- Solo inserta los que faltan, por SKU; nunca actualiza. La categoría se busca por nombre.
-- StockActual empieza en 0: el stock lo ponen los movimientos (feature movimientos-stock), así el
-- kárdex cuadra con el stock. Algunos tienen StockMinimo > 0 para que la marca de bajo stock se vea.
USE InventarioDB;
GO

MERGE dbo.Productos AS destino
USING (
    SELECT p.SKU, p.Nombre, p.Descripcion, c.Id AS CategoriaId, p.PrecioUnitario, p.StockMinimo
    FROM (VALUES
        (N'ELE-001', N'Audífonos inalámbricos',        N'Audífonos Bluetooth con estuche de carga.', N'Electrónica',  899.00, 5),
        (N'ELE-002', N'Extensión eléctrica 3 m',       N'Extensión de 3 contactos con tierra.',      N'Electrónica',  149.50, 10),
        (N'ELE-003', N'Cargador USB-C 20 W',           N'Cargador de pared de carga rápida.',        N'Electrónica',  299.90, 0),
        (N'ELE-004', N'Mouse óptico',                  N'Mouse alámbrico USB.',                      N'Electrónica',  189.00, 0),
        (N'PAP-001', N'Cuaderno de 100 hojas',         N'Cuaderno profesional de raya.',             N'Papelería',     45.00, 20),
        (N'PAP-002', N'Bolígrafo azul (caja de 12)',   N'Bolígrafos de punto mediano.',              N'Papelería',     72.50, 0),
        (N'PAP-003', N'Paquete de hojas carta',        N'500 hojas blancas tamaño carta.',           N'Papelería',    119.00, 5),
        (N'PAP-004', N'Engrapadora',                   N'Engrapadora de escritorio metálica.',       N'Papelería',     98.00, 0),
        (N'LIM-001', N'Detergente líquido 1 L',        N'Detergente multiusos.',                     N'Limpieza',      54.90, 10),
        (N'LIM-002', N'Jabón para manos 500 ml',       N'Jabón líquido antibacterial.',              N'Limpieza',      38.00, 0),
        (N'LIM-003', N'Escoba de cerdas suaves',       N'Escoba con mango de madera.',               N'Limpieza',      85.00, 0),
        (N'LIM-004', N'Paño de microfibra',            N'Paño reutilizable para superficies.',       N'Limpieza',      25.00, 15),
        (N'HER-001', N'Martillo de uña',               N'Martillo de 16 oz con mango de fibra.',     N'Herramientas', 159.00, 0),
        (N'HER-002', N'Juego de desarmadores',         N'6 piezas, punta plana y de cruz.',          N'Herramientas', 210.00, 3),
        (N'HER-003', N'Cinta métrica 5 m',             N'Cinta métrica con freno.',                  N'Herramientas',  89.90, 0),
        (N'HER-004', N'Llave ajustable 10"',           N'Llave perica de acero.',                    N'Herramientas', 175.00, 0),
        (N'ALI-001', N'Piña en almíbar 800 g',         N'Rebanadas de piña en lata.',                N'Alimentos',     42.50, 12),
        (N'ALI-002', N'Arroz 1 kg',                    N'Arroz blanco grano largo.',                 N'Alimentos',     32.00, 25),
        (N'ALI-003', N'Café molido 400 g',             N'Café de altura tostado medio.',             N'Alimentos',    125.00, 0),
        (N'ALI-004', N'Aceite de oliva 500 ml',        N'Aceite de oliva extra virgen.',             N'Alimentos',    149.00, 0)
    ) AS p (SKU, Nombre, Descripcion, Categoria, PrecioUnitario, StockMinimo)
    JOIN dbo.Categorias AS c ON c.Nombre = p.Categoria
) AS origen
ON destino.SKU = origen.SKU
WHEN NOT MATCHED BY TARGET THEN
    INSERT (SKU, Nombre, Descripcion, CategoriaId, PrecioUnitario, StockMinimo)
    VALUES (origen.SKU, origen.Nombre, origen.Descripcion, origen.CategoriaId, origen.PrecioUnitario, origen.StockMinimo);
GO
