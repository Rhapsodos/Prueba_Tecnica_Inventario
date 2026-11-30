using InventarioDb.Tests.Infrastructure;
using Microsoft.Data.SqlClient;
using Testcontainers.MsSql;
namespace Inventario.IntegrationTests.Infrastructure
{
    public sealed class ApiFixture : IAsyncLifetime, IDisposable
    {
        private const string Image = "mcr.microsoft.com/mssql/server:2022-latest";
        private readonly MsSqlContainer container = new MsSqlBuilder(Image).Build();
        private readonly string appPassword = "Api_" + Guid.NewGuid().ToString("N") + "9!";
        private InventoryApiFactory? factory;
        public HttpClient CreateClient() =>
            (factory ?? throw new InvalidOperationException("The API fixture has not started.")).CreateClient();
        public async Task InitializeAsync()
        {
            await container.StartAsync();
            var variables = new Dictionary<string, string> { ["APP_DB_PASSWORD"] = appPassword };
            await SqlScriptRunner.RunFolderAsync(container.GetConnectionString(), RepoPaths.Scripts, variables);
            factory = new InventoryApiFactory(ApiUserConnectionString());
        }
        public async Task DisposeAsync() => await container.DisposeAsync();
        public void Dispose() => factory?.Dispose();
        private string ApiUserConnectionString() =>
            new SqlConnectionStringBuilder(container.GetConnectionString())
            {
                UserID = "InventarioApi",
                Password = appPassword,
                InitialCatalog = "InventarioDB",
            }.ConnectionString;
    }
}
