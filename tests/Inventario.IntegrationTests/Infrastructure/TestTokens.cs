using System.Security.Cryptography;
using Microsoft.IdentityModel.Tokens;
namespace Inventario.IntegrationTests.Infrastructure
{
    public static class TestTokens
    {
        public const string Issuer = "https://auth.tests.inventario.local/realms/inventario";
        public const string Audience = "inventario-api";
        public const string ReadScope = "inventario.read";
        public const string WriteScope = "inventario.write";
        public static readonly SymmetricSecurityKey SigningKey = new(RandomNumberGenerator.GetBytes(32)) { KeyId = "tests" };
    }
}
