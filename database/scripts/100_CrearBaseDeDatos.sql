-- Crea la base InventarioDB con collation Modern_Spanish_CI_AS.
-- Si ya existe se deja tal cual (no se cambia ni se comprueba su collation): así el script es
-- repetible y respeta el volumen persistente. Para empezar de cero: docker compose down -v.
-- Corre en master.
IF DB_ID(N'InventarioDB') IS NULL
    CREATE DATABASE InventarioDB COLLATE Modern_Spanish_CI_AS;
GO
