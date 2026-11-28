using InventarioDb.Tests.Infrastructure;
using Microsoft.Data.SqlClient;

namespace InventarioDb.Tests.CatalogoDocker;

/// <summary>
/// The API's login InventarioApi reads, executes, updates and deletes, but cannot insert directly
/// or change the schema (owner decision, see 190_UsuarioAplicacion.sql). Foreign keys still block
/// deleting rows that others depend on.
/// </summary>
[Collection(SqlServerGroup.Name)]
public class UsuarioAplicacionTests(SqlServerFixture db)
{
    private const int PermissionDenied = 229;
    private const int CreateTableDenied = 262;
    private const int ForeignKeyViolation = 547;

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
    [InlineData("UPDATE dbo.Productos SET PrecioUnitario = 1, FechaModificacion = SYSUTCDATETIME() WHERE SKU = N'ELE-001';")]
    [InlineData("UPDATE dbo.Categorias SET Activo = 0, FechaModificacion = SYSUTCDATETIME() WHERE Nombre = N'Alimentos';")]
    [InlineData("DELETE FROM dbo.Productos WHERE SKU = N'ELE-001';")]
    public async Task IsAllowedToUpdateAndDelete(string sql)
    {
        var antes = await SnapshotAsync();

        Assert.Equal(1, await RolledBackNonQueryAsync(sql));

        Assert.Equal(antes, await SnapshotAsync());
    }

    [Theory]
    [InlineData("INSERT dbo.Categorias (Nombre) VALUES (N'No permitida');", PermissionDenied)]
    [InlineData("CREATE TABLE dbo.NoPermitida (Id INT);", CreateTableDenied)]
    [InlineData("DELETE FROM dbo.Categorias WHERE Nombre = N'Alimentos';", ForeignKeyViolation)]
    public async Task IsRefusedAndChangesNothing(string sql, int expectedError)
    {
        var antes = await SnapshotAsync();

        var ex = await Assert.ThrowsAsync<SqlException>(() => RolledBackNonQueryAsync(sql));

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
                (SELECT CHECKSUM_AGG(CHECKSUM(SKU, PrecioUnitario, FechaModificacion)) FROM InventarioDB.dbo.Productos), '|',
                (SELECT CHECKSUM_AGG(CHECKSUM(Nombre, Activo, FechaModificacion)) FROM InventarioDB.dbo.Categorias), '|',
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
            await transaction.RollbackAsync();
        }
    }
#pragma warning restore CA2100
}
