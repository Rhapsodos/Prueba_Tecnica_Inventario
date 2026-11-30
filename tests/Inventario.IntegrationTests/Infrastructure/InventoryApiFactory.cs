using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
namespace Inventario.IntegrationTests.Infrastructure
{
    public sealed class InventoryApiFactory(InventoryApiSettings settings) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder) =>
            builder
                .UseEnvironment("Testing")
                .UseSetting(InventoryApiSettings.ConnectionVariable, settings.ConnectionString)
                .UseSetting(InventoryApiSettings.AuthorityVariable, settings.Authority)
                .UseSetting(InventoryApiSettings.AudienceVariable, settings.Audience)
                .UseSetting(InventoryApiSettings.TokenUrlVariable, InventoryApiSettings.TokenUrl)
                .ConfigureTestServices(services =>
                    services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, TrustTestSigningKey));
        private static void TrustTestSigningKey(JwtBearerOptions options)
        {
            options.ConfigurationManager = null;
            options.TokenValidationParameters.ValidIssuer = TestTokens.Issuer;
            options.TokenValidationParameters.IssuerSigningKey = TestTokens.SigningKey;
        }
    }
}
