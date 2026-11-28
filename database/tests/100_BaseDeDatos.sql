-- La base InventarioDB existe y usa la collation Modern_Spanish_CI_AS.
IF DB_ID(N'InventarioDB') IS NULL
    THROW 50100, 'No existe la base InventarioDB.', 1;

IF CAST(DATABASEPROPERTYEX(N'InventarioDB', 'Collation') AS NVARCHAR(128)) <> N'Modern_Spanish_CI_AS'
    THROW 50101, 'InventarioDB no usa la collation Modern_Spanish_CI_AS.', 1;
GO
