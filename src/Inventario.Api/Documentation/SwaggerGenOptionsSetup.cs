using Inventario.Api.Security;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;
namespace Inventario.Api.Documentation
{
    public sealed class SwaggerGenOptionsSetup(IOptions<OAuthOptions> oauth) : IConfigureOptions<SwaggerGenOptions>
    {
        public const string SchemeName = "oauth2";
        private static readonly string[] XmlDocumentationNames = ["Inventario.Api.xml", "Inventario.Application.xml"];
        public void Configure(SwaggerGenOptions options)
        {
            ArgumentNullException.ThrowIfNull(options);
            options.SwaggerDoc("v1", ApiInformation());
            options.AddSecurityDefinition(SchemeName, ClientCredentialsScheme());
            options.OperationFilter<AuthorizeOperationFilter>();
            foreach (var file in XmlDocumentationFiles())
            {
                options.IncludeXmlComments(file);
            }
        }
        private static OpenApiInfo ApiInformation() => new()
        {
            Title = "Inventario API",
            Version = "v1",
            Description = "Products, categories and inventory movements over InventarioDB. "
                + "Every endpoint needs an OAuth2 access token (client credentials): "
                + "GET needs the inventario.read scope; POST, PUT and DELETE also need inventario.write.",
        };
        private OpenApiSecurityScheme ClientCredentialsScheme() => new()
        {
            Type = SecuritySchemeType.OAuth2,
            Description = "OAuth2 client credentials flow against the authorization server (Keycloak).",
            Flows = new OpenApiOAuthFlows
            {
                ClientCredentials = new OpenApiOAuthFlow
                {
                    TokenUrl = new Uri(oauth.Value.EffectiveTokenUrl),
                    Scopes = new Dictionary<string, string>
                    {
                        [AccessScopes.Read] = "Read categories, products and movements.",
                        [AccessScopes.Write] = "Create, update and deactivate categories and products; register movements.",
                    },
                },
            },
        };
        private static IEnumerable<string> XmlDocumentationFiles() =>
            XmlDocumentationNames
                .Select(name => Path.Combine(AppContext.BaseDirectory, name))
                .Where(File.Exists);
    }
}
