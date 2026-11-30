using Inventario.IntegrationTests.Infrastructure;
namespace Inventario.IntegrationTests.Configuration
{
    public sealed class ConfigurationTests
    {
        private static readonly InventoryApiSettings Valid = new("Server=localhost;Database=InventarioDB");
        [Fact]
        public void TheApiRefusesToStartWithoutTheConnectionVariable() =>
            AssertRefusesToStart(Valid with { ConnectionString = string.Empty }, InventoryApiSettings.ConnectionVariable);
        [Fact]
        public void TheApiRefusesToStartWithoutTheAuthority() =>
            AssertRefusesToStart(Valid with { Authority = string.Empty }, InventoryApiSettings.AuthorityVariable);
        [Fact]
        public void TheApiRefusesToStartWithoutTheAudience() =>
            AssertRefusesToStart(Valid with { Audience = string.Empty }, InventoryApiSettings.AudienceVariable);
        private static void AssertRefusesToStart(InventoryApiSettings settings, string missingVariable)
        {
            using var factory = new InventoryApiFactory(settings);
            var exception = Assert.ThrowsAny<Exception>(() => factory.CreateClient());
            Assert.Contains(missingVariable, exception.ToString(), StringComparison.Ordinal);
        }
    }
}
