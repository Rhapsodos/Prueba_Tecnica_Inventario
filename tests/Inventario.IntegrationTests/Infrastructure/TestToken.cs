using System.Security.Cryptography;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
namespace Inventario.IntegrationTests.Infrastructure
{
    public sealed record TestToken(IReadOnlyList<string> Scopes)
    {
        public static TestToken FullAccess => new([TestTokens.ReadScope, TestTokens.WriteScope]);
        public static TestToken ReadOnly => new([TestTokens.ReadScope]);
        public static TestToken WriteOnly => new([TestTokens.WriteScope]);
        public string Audience { get; init; } = TestTokens.Audience;
        public TimeSpan Lifetime { get; init; } = TimeSpan.FromMinutes(5);
        public SecurityKey SigningKey { get; init; } = TestTokens.SigningKey;
        public static SecurityKey UnknownKey() => new SymmetricSecurityKey(RandomNumberGenerator.GetBytes(32)) { KeyId = "unknown" };
        public string Serialize()
        {
            var expires = DateTime.UtcNow + Lifetime;
            var descriptor = new SecurityTokenDescriptor
            {
                Issuer = TestTokens.Issuer,
                Audience = Audience,
                NotBefore = expires.AddMinutes(-10),
                IssuedAt = expires.AddMinutes(-10),
                Expires = expires,
                Claims = new Dictionary<string, object> { ["scope"] = string.Join(' ', Scopes), ["azp"] = "tests" },
                SigningCredentials = new SigningCredentials(SigningKey, SecurityAlgorithms.HmacSha256),
            };

            return new JsonWebTokenHandler().CreateToken(descriptor);
        }
    }
}
