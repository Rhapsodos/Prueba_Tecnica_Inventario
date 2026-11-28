using InventarioDb.Tests.Infrastructure;
using Microsoft.Data.SqlClient;

namespace InventarioDb.Tests.CatalogoDocker;

/// <summary>The sample data is insert-only: re-running the scripts never undoes later changes.</summary>
[Collection(SqlServerGroup.Name)]
public class DatosEjemploTests(SqlServerFixture db)
{
    private const string Sku = "ELE-001";

    [Fact]
    public async Task RerunningScriptsKeepsChangesMadeLater()
    {
        var original = await GetDescripcionAsync();
        const string cambiada = "Descripción cambiada por la API (prueba)";

        await SetDescripcionAsync(cambiada);
        try
        {
            await SqlScriptRunner.RunFolderAsync(db.ConnectionString, RepoPaths.Scripts, db.Variables);

            Assert.Equal(cambiada, await GetDescripcionAsync());
        }
        finally
        {
            await SetDescripcionAsync(original);
        }
    }

    private async Task<string?> GetDescripcionAsync()
    {
        await using var connection = new SqlConnection(db.ConnectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(
            "SELECT Descripcion FROM InventarioDB.dbo.Productos WHERE SKU = @sku;", connection);
        command.Parameters.AddWithValue("@sku", Sku);

        var value = await command.ExecuteScalarAsync();
        Assert.NotNull(value);
        return value as string;
    }

    private async Task SetDescripcionAsync(string? descripcion)
    {
        await using var connection = new SqlConnection(db.ConnectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(
            "UPDATE InventarioDB.dbo.Productos SET Descripcion = @descripcion WHERE SKU = @sku;", connection);
        command.Parameters.AddWithValue("@descripcion", (object?)descripcion ?? DBNull.Value);
        command.Parameters.AddWithValue("@sku", Sku);

        Assert.Equal(1, await command.ExecuteNonQueryAsync());
    }
}
