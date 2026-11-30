using System.Security.Claims;
using Inventario.Api.Security;
namespace Inventario.UnitTests.Api
{
    public sealed class AccessScopesTests
    {
        [Theory]
        [InlineData("inventario.read inventario.write", AccessScopes.Write, true)]
        [InlineData("profile inventario.read", AccessScopes.Read, true)]
        [InlineData("inventario.read", AccessScopes.Write, false)]
        [InlineData("inventario.readonly", AccessScopes.Read, false)]
        [InlineData("", AccessScopes.Read, false)]
        public void ChecksTheSpaceSeparatedScopeClaim(string scopeClaim, string scope, bool expected)
        {
            var user = new ClaimsPrincipal(new ClaimsIdentity([new Claim(AccessScopes.ClaimType, scopeClaim)], "Bearer"));
            Assert.Equal(expected, AccessScopes.IsGranted(user, scope));
        }
        [Fact]
        public void AUserWithoutScopesHasNone() =>
            Assert.False(AccessScopes.IsGranted(new ClaimsPrincipal(new ClaimsIdentity()), AccessScopes.Read));
    }
}
