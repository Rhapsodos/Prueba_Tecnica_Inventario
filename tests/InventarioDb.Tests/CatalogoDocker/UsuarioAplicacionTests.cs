using InventarioDb.Tests.Infrastructure;
using Microsoft.Data.SqlClient;

namespace InventarioDb.Tests.CatalogoDocker;

/// <summary>
/// The API's login InventarioApi reads, inserts and updates the catalog (owner decision, see
/// 190_UsuarioAplicacion.sql), but cannot delete, change StockActual directly or change the schema.
/// </summary>
[Collection(SqlServerGroup.Name)]
public class UsuarioAplicacionTests(SqlServerFixture db)
{
    private const int PermissionDenied = 229;
    private const int ColumnPermissionDenied = 230;
    private const int CreateTableDenied = 262;

    /// <summary>TR_Productos_StockInicialCero: a new product must start with StockActual = 0.</summary>
    private const int NewProductWithStock = 52010;

    [Fact]
    public async Task ConnectsToInventarioDb()
    {
        Assert.Equal("InventarioDB", await ScalarAsync("SELECT DB_NAME();"));
        Assert.Equal(SqlServerFixture.AppUser, await ScalarAsync("SELECT USER_NAME();"));
    }

    [Fact]
    public async Task ReadsProductosWithTheirCategorias() =>
        Assert.Equal(20, await ScalarAsync(
            "SELECT COUNT(*) FROM dbo.Productos AS p JOIN dbo.Categorias AS c ON c.Id = p.CategoriaId;"));

    [Theory]
    [InlineData("INSERT dbo.Categorias (Nombre, Descripcion) VALUES (N'Jardinería', N'Prueba');")]
    [InlineData("INSERT dbo.Productos (SKU, Nombre, CategoriaId, PrecioUnitario, StockMinimo) SELECT N'TST-API', N'Prueba', MIN(Id), 9.99, 2 FROM dbo.Categorias;")]
    [InlineData("UPDATE dbo.Productos SET PrecioUnitario = 1.50, Nombre = N'Editado', FechaModificacion = SYSUTCDATETIME() WHERE SKU = N'ELE-001';")]
    [InlineData("UPDATE dbo.Productos SET Activo = 0, FechaModificacion = SYSUTCDATETIME() WHERE SKU = N'ELE-001';")]
    [InlineData("UPDATE dbo.Categorias SET Descripcion = N'Editada', FechaModificacion = SYSUTCDATETIME() WHERE Nombre = N'Alimentos';")]
    public async Task InsertsAndUpdatesTheCatalog(string sql)
    {
        var antes = await SnapshotAsync();

        Assert.Equal(1, await RolledBackNonQueryAsync(sql));

        Assert.Equal(antes, await SnapshotAsync());
    }

    [Theory]
    [InlineData("DELETE FROM dbo.Productos WHERE SKU = N'ELE-001';", PermissionDenied)]
    [InlineData("DELETE FROM dbo.Categorias WHERE Nombre = N'Alimentos';", PermissionDenied)]
    [InlineData("UPDATE dbo.Productos SET StockActual = 999 WHERE SKU = N'ELE-001';", ColumnPermissionDenied)]
    [InlineData("UPDATE dbo.Productos SET FechaCreacion = SYSUTCDATETIME() WHERE SKU = N'ELE-001';", ColumnPermissionDenied)]
    [InlineData("CREATE TABLE dbo.NoPermitida (Id INT);", CreateTableDenied)]
    [InlineData("INSERT dbo.Productos (SKU, Nombre, CategoriaId, PrecioUnitario, StockActual) SELECT N'TST-API', N'Prueba', MIN(Id), 1, 5 FROM dbo.Categorias;", NewProductWithStock)]
    public async Task IsDeniedAndChangesNothing(string sql, int expectedError)
    {
        var antes = await SnapshotAsync();

        var ex = await Assert.ThrowsAsync<SqlException>(() => RolledBackNonQueryAsync(sql));

        Assert.Equal(expectedError, ex.Number);
        Assert.Equal(antes, await SnapshotAsync());
    }

    /// <summary>Row counts and checksums of the catalog, read as sa.</summary>
    private async Task<string> SnapshotAsync()
    {
        await using var connection = new SqlConnection(db.ConnectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(
            """
            SELECT CONCAT(
                (SELECT COUNT(*) FROM InventarioDB.dbo.Categorias), '|',
                (SELECT COUNT(*) FROM InventarioDB.dbo.Productos), '|',
                (SELECT CHECKSUM_AGG(CHECKSUM(SKU, Nombre, PrecioUnitario, StockActual, Activo, FechaCreacion, FechaModificacion))
                 FROM InventarioDB.dbo.Productos), '|',
                (SELECT CHECKSUM_AGG(CHECKSUM(Nombre, Descripcion, Activo, FechaModificacion)) FROM InventarioDB.dbo.Categorias), '|',
                OBJECT_ID(N'InventarioDB.dbo.NoPermitida'));
            """,
            connection);

        return (string)(await command.ExecuteScalarAsync())!;
    }

#pragma warning disable CA2100 // SQL comes from the test's own constants.
    private async Task<object?> ScalarAsync(string sql)
    {
        await using var connection = new SqlConnection(db.AppConnectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        return await command.ExecuteScalarAsync();
    }

    /// <summary>Runs as InventarioApi inside a transaction that is always rolled back.</summary>
    private async Task<int> RolledBackNonQueryAsync(string sql)
    {
        await using var connection = new SqlConnection(db.AppConnectionString);
        await connection.OpenAsync();
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync();
        try
        {
            await using var command = new SqlCommand(sql, connection, transaction);
            return await command.ExecuteNonQueryAsync();
        }
        finally
        {
            // A trigger error already rolled the transaction back on the server.
            if (transaction.Connection is not null)
            {
                await transaction.RollbackAsync();
            }
        }
    }
#pragma warning restore CA2100
}
