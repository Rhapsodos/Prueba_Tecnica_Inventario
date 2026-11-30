using Inventario.IntegrationTests.Infrastructure;
namespace Inventario.IntegrationTests.Configuration
{
    public sealed class ConfigurationTests
    {
        [Fact]
        public void TheApiRefusesToStartWithoutTheConnectionVariable()
        {
            using var factory = new InventoryApiFactory(string.Empty);
            var exception = Assert.ThrowsAny<Exception>(() => factory.CreateClient());
            Assert.Contains(InventoryApiFactory.ConnectionVariable, exception.ToString(), StringComparison.Ordinal);
        }
    }
}
