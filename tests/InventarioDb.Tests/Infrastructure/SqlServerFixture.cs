using Microsoft.Data.SqlClient;
using Testcontainers.MsSql;

namespace InventarioDb.Tests.Infrastructure;

/// <summary>
/// One isolated SQL Server 2022 per test run, on a random host port (never a fixed one).
/// All of <c>database/scripts</c> runs twice, proving the scripts can be repeated.
/// </summary>
public sealed class SqlServerFixture : IAsyncLifetime
{
    public const string Image = "mcr.microsoft.com/mssql/server:2022-latest";

    /// <summary>Login and database user the API connects with (created by 190_UsuarioAplicacion.sql).</summary>
    public const string AppUser = "InventarioApi";

    private readonly MsSqlContainer _container = new MsSqlBuilder(Image).Build();

    /// <summary>Random, policy-compliant password per run for the app login; never stored anywhere.</summary>
    public string AppPassword { get; } = "Api_" + Guid.NewGuid().ToString("N") + "9!";

    /// <summary>sqlcmd variables the scripts expect (compose passes the same ones from .env).</summary>
    public IReadOnlyDictionary<string, string> Variables => new Dictionary<string, string>
    {
        ["APP_DB_PASSWORD"] = AppPassword,
    };

    /// <summary>Connection string as <c>sa</c> to <c>master</c>. Scripts and tests pick their database with USE.</summary>
    public string ConnectionString => _container.GetConnectionString();

    /// <summary>Connection string as the app user <c>InventarioApi</c> to <c>InventarioDB</c>.</summary>
    public string AppConnectionString => new SqlConnectionStringBuilder(ConnectionString)
    {
        UserID = AppUser,
        Password = AppPassword,
        InitialCatalog = "InventarioDB",
    }.ConnectionString;

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
        await SqlScriptRunner.RunFolderAsync(ConnectionString, RepoPaths.Scripts, Variables);
        await SqlScriptRunner.RunFolderAsync(ConnectionString, RepoPaths.Scripts, Variables);
    }

    public async Task DisposeAsync() => await _container.DisposeAsync();
}

/// <summary>Put <c>[Collection(SqlServerGroup.Name)]</c> on any test class that needs the database.</summary>
[CollectionDefinition(Name)]
public sealed class SqlServerGroup : ICollectionFixture<SqlServerFixture>
{
    public const string Name = "SqlServer";
}
