namespace Inventario.Api.Security
{
    public sealed record OAuthOptions
    {
        public const string AuthorityVariable = "INVENTARIO_AUTH_AUTHORITY";
        public const string AudienceVariable = "INVENTARIO_AUTH_AUDIENCE";
        public const string MetadataAddressVariable = "INVENTARIO_AUTH_METADATA_ADDRESS";
        public const string TokenUrlVariable = "INVENTARIO_AUTH_TOKEN_URL";
        public const string RequireHttpsVariable = "INVENTARIO_AUTH_REQUIRE_HTTPS";
        public const string MissingSettingsMessage =
            "Set the " + AuthorityVariable + " and " + AudienceVariable + " environment variables (OAuth2 issuer and audience of the access tokens).";
        private const string KeycloakTokenPath = "/protocol/openid-connect/token";
        public string Authority { get; set; } = string.Empty;
        public string Audience { get; set; } = string.Empty;
        public string? MetadataAddress { get; set; }
        public string? TokenUrl { get; set; }
        public bool RequireHttpsMetadata { get; set; } = true;
        public bool IsConfigured => !string.IsNullOrWhiteSpace(Authority) && !string.IsNullOrWhiteSpace(Audience);
        public string EffectiveTokenUrl =>
            string.IsNullOrWhiteSpace(TokenUrl) ? Authority.TrimEnd('/') + KeycloakTokenPath : TokenUrl;
        public void ReadFrom(IConfiguration configuration)
        {
            ArgumentNullException.ThrowIfNull(configuration);
            Authority = configuration[AuthorityVariable] ?? string.Empty;
            Audience = configuration[AudienceVariable] ?? string.Empty;
            MetadataAddress = configuration[MetadataAddressVariable];
            TokenUrl = configuration[TokenUrlVariable];
            RequireHttpsMetadata = !string.Equals(configuration[RequireHttpsVariable], "false", StringComparison.OrdinalIgnoreCase);
        }
    }
}
