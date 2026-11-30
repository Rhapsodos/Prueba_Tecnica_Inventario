using Inventario.Api.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
namespace Inventario.UnitTests.Api
{
    public sealed class OAuthConfigurationTests
    {
        [Fact]
        public void ReadsEverySettingFromTheEnvironmentVariables()
        {
            var options = new OAuthOptions();
            options.ReadFrom(Configuration(new()
            {
                [OAuthOptions.AuthorityVariable] = "http://localhost:8081/realms/inventario",
                [OAuthOptions.AudienceVariable] = "inventario-api",
                [OAuthOptions.MetadataAddressVariable] = "http://keycloak:8080/realms/inventario/.well-known/openid-configuration",
                [OAuthOptions.TokenUrlVariable] = "http://localhost:8081/token",
                [OAuthOptions.RequireHttpsVariable] = "FALSE",
            }));
            Assert.Equal("http://localhost:8081/realms/inventario", options.Authority);
            Assert.Equal("inventario-api", options.Audience);
            Assert.Equal("http://keycloak:8080/realms/inventario/.well-known/openid-configuration", options.MetadataAddress);
            Assert.Equal("http://localhost:8081/token", options.EffectiveTokenUrl);
            Assert.False(options.RequireHttpsMetadata);
        }
        [Fact]
        public void RequiresHttpsAndIsNotConfiguredByDefault()
        {
            var options = new OAuthOptions();
            options.ReadFrom(Configuration([]));
            Assert.True(options.RequireHttpsMetadata);
            Assert.False(options.IsConfigured);
        }
        [Fact]
        public void ConfiguresTheJwtBearerValidation()
        {
            var settings = new OAuthOptions { Authority = "https://idp/realms/inventario", Audience = "inventario-api", MetadataAddress = "https://idp/meta" };
            var jwt = new JwtBearerOptions();
            new JwtBearerOptionsSetup(Options.Create(settings)).Configure(JwtBearerDefaults.AuthenticationScheme, jwt);
            Assert.Equal(("https://idp/realms/inventario", "inventario-api", "https://idp/meta"), (jwt.Authority, jwt.Audience, jwt.MetadataAddress));
            Assert.True(jwt.RequireHttpsMetadata);
            Assert.False(jwt.MapInboundClaims);
        }
        private static IConfiguration Configuration(Dictionary<string, string?> values) =>
            new ConfigurationBuilder().AddInMemoryCollection(values).Build();
    }
}
