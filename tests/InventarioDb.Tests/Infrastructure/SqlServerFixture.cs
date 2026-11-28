using Testcontainers.MsSql;

namespace InventarioDb.Tests.Infrastructure;

/// <summary>
/// One isolated SQL Server 2022 per test run, on a random host port (never a fixed one).
/// All of <c>database/scripts</c> runs twice, proving the scripts can be repeated.
/// </summary>
public sealed class SqlServerFixture : IAsyncLifetime
{
    public const string Image = "mcr.microsoft.com/mssql/server:2022-latest";

    private readonly MsSqlContainer _container = new MsSqlBuilder(Image).Build();

    /// <summary>Connection string as <c>sa</c> to <c>master</c>. Scripts and tests pick their database with USE.</summary>
    public string ConnectionString => _container.GetConnectionString();

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
        await SqlScriptRunner.RunFolderAsync(ConnectionString, RepoPaths.Scripts);
        await SqlScriptRunner.RunFolderAsync(ConnectionString, RepoPaths.Scripts);
    }

    public async Task DisposeAsync() => await _container.DisposeAsync();
}

/// <summary>Put <c>[Collection(SqlServerGroup.Name)]</c> on any test class that needs the database.</summary>
[CollectionDefinition(Name)]
public sealed class SqlServerGroup : ICollectionFixture<SqlServerFixture>
{
    public const string Name = "SqlServer";
}
