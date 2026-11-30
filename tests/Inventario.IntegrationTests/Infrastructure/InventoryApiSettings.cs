namespace Inventario.IntegrationTests.Infrastructure
{
    public sealed record InventoryApiSettings(string ConnectionString)
    {
        public const string ConnectionVariable = "INVENTARIO_DB_CONNECTION";
        public const string AuthorityVariable = "INVENTARIO_AUTH_AUTHORITY";
        public const string AudienceVariable = "INVENTARIO_AUTH_AUDIENCE";
        public const string TokenUrlVariable = "INVENTARIO_AUTH_TOKEN_URL";
        public const string TokenUrl = TestTokens.Issuer + "/protocol/openid-connect/token";
        public string Authority { get; init; } = TestTokens.Issuer;
        public string Audience { get; init; } = TestTokens.Audience;
    }
}
