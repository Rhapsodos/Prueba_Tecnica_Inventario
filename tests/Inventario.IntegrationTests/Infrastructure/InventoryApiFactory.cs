using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
namespace Inventario.IntegrationTests.Infrastructure
{
    public sealed class InventoryApiFactory(string connectionString) : WebApplicationFactory<Program>
    {
        public const string ConnectionVariable = "INVENTARIO_DB_CONNECTION";
        protected override void ConfigureWebHost(IWebHostBuilder builder) =>
            builder.UseEnvironment("Testing").UseSetting(ConnectionVariable, connectionString);
    }
}
