using InventarioDb.Tests.Infrastructure;
using Microsoft.Data.SqlClient;

namespace InventarioDb.Tests.CatalogoDocker;

/// <summary>The API's login InventarioApi reads, but cannot delete, insert, update or change the schema.</summary>
[Collection(SqlServerGroup.Name)]
public class UsuarioAplicacionTests(SqlServerFixture db)
{
    private const int PermissionDenied = 229;
    private const int CreateTableDenied = 262;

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
    [InlineData("DELETE FROM dbo.Productos WHERE SKU = N'ELE-001';", PermissionDenied)]
    [InlineData("DELETE FROM dbo.Categorias WHERE Nombre = N'Alimentos';", PermissionDenied)]
    [InlineData("INSERT dbo.Categorias (Nombre) VALUES (N'No permitida');", PermissionDenied)]
    [InlineData("UPDATE dbo.Productos SET PrecioUnitario = 0 WHERE SKU = N'ELE-001';", PermissionDenied)]
    [InlineData("CREATE TABLE dbo.NoPermitida (Id INT);", CreateTableDenied)]
    public async Task IsDeniedAndChangesNothing(string sql, int expectedError)
    {
        var antes = await SnapshotAsync();

        var ex = await Assert.ThrowsAsync<SqlException>(() => ScalarAsync(sql));

        Assert.Equal(expectedError, ex.Number);
        Assert.Equal(antes, await SnapshotAsync());
    }

    /// <summary>Row counts and a checksum of the catalog, read as sa.</summary>
    private async Task<string> SnapshotAsync()
    {
        await using var connection = new SqlConnection(db.ConnectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(
            """
            SELECT CONCAT(
                (SELECT COUNT(*) FROM InventarioDB.dbo.Categorias), '|',
                (SELECT COUNT(*) FROM InventarioDB.dbo.Productos), '|',
                (SELECT CHECKSUM_AGG(CHECKSUM(SKU, PrecioUnitario)) FROM InventarioDB.dbo.Productos), '|',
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
#pragma warning restore CA2100
}
