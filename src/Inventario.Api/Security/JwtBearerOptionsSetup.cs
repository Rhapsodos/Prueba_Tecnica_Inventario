using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
namespace Inventario.Api.Security
{
    public sealed class JwtBearerOptionsSetup(IOptions<OAuthOptions> oauth) : IConfigureNamedOptions<JwtBearerOptions>
    {
        public void Configure(string? name, JwtBearerOptions options) => Configure(options);
        public void Configure(JwtBearerOptions options)
        {
            ArgumentNullException.ThrowIfNull(options);
            var settings = oauth.Value;
            options.Authority = settings.Authority;
            options.Audience = settings.Audience;
            options.MetadataAddress = settings.MetadataAddress ?? string.Empty;
            options.RequireHttpsMetadata = settings.RequireHttpsMetadata;
            options.MapInboundClaims = false;
        }
    }
}
