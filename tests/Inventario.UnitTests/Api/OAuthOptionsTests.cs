using Inventario.Api.Security;
namespace Inventario.UnitTests.Api
{
    public sealed class OAuthOptionsTests
    {
        private static readonly OAuthOptions Valid = new()
        {
            Authority = "http://localhost:8081/realms/inventario",
            Audience = "inventario-api",
        };
        [Fact]
        public void NeedsTheAuthorityAndTheAudience()
        {
            Assert.True(Valid.IsConfigured);
            Assert.False((Valid with { Authority = " " }).IsConfigured);
            Assert.False((Valid with { Audience = "" }).IsConfigured);
        }
        [Fact]
        public void DerivesTheKeycloakTokenUrlFromTheAuthority() =>
            Assert.Equal("http://localhost:8081/realms/inventario/protocol/openid-connect/token", Valid.EffectiveTokenUrl);
        [Fact]
        public void PrefersAnExplicitTokenUrl() =>
            Assert.Equal("https://idp/token", (Valid with { TokenUrl = "https://idp/token" }).EffectiveTokenUrl);
        [Fact]
        public void ExplainsWhichVariablesAreMissing()
        {
            Assert.Contains(OAuthOptions.AuthorityVariable, OAuthOptions.MissingSettingsMessage, StringComparison.Ordinal);
            Assert.Contains(OAuthOptions.AudienceVariable, OAuthOptions.MissingSettingsMessage, StringComparison.Ordinal);
        }
    }
}
