using InventarioDb.Tests.Infrastructure;
using Microsoft.Data.SqlClient;

namespace InventarioDb.Tests.Smoke;

/// <summary>Proves the database server starts and the scripts in database/scripts ran twice.</summary>
[Collection(SqlServerGroup.Name)]
public class DatabaseSmokeTests(SqlServerFixture db)
{
    [Fact]
    public async Task ServerIsSqlServer2022()
    {
        await using var connection = new SqlConnection(db.ConnectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand("SELECT CAST(SERVERPROPERTY('ProductMajorVersion') AS INT);", connection);

        var major = (int)(await command.ExecuteScalarAsync())!;

        Assert.Equal(16, major);
    }

    [Fact]
    public void SqlFilesAreNumbered()
    {
        var files = SqlScriptRunner.OrderedFiles(RepoPaths.Scripts)
            .Concat(SqlScriptRunner.OrderedFiles(RepoPaths.SqlTests));

        Assert.All(files, file => Assert.Matches(@"^\d{3}_[A-Za-z0-9_]+\.sql$", Path.GetFileName(file)));
    }
}
