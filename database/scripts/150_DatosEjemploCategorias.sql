-- Datos de ejemplo: 5 categorías (ficticias).
-- Solo inserta las que faltan, por Nombre; nunca actualiza: volver a correrlo no deshace cambios
-- hechos después por la API.
USE InventarioDB;
GO

MERGE dbo.Categorias AS destino
USING (VALUES
    (N'Electrónica',  N'Aparatos y accesorios eléctricos y electrónicos.'),
    (N'Papelería',    N'Artículos de oficina y escritura.'),
    (N'Limpieza',     N'Productos para limpieza del hogar y la oficina.'),
    (N'Herramientas', N'Herramientas manuales y de medición.'),
    (N'Alimentos',    N'Alimentos no perecederos.')
) AS origen (Nombre, Descripcion)
ON destino.Nombre = origen.Nombre
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Nombre, Descripcion) VALUES (origen.Nombre, origen.Descripcion);
GO
