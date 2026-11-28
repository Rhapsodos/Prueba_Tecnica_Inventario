-- Smoke test of the T-SQL test runner: the server answers and is SQL Server 2022 (major 16).
-- Pattern for every T-SQL test: check, and THROW 50000+ with a clear message when it fails.
IF CAST(SERVERPROPERTY('ProductMajorVersion') AS INT) <> 16
    THROW 50000, 'Se esperaba SQL Server 2022 (versión 16).', 1;
GO
