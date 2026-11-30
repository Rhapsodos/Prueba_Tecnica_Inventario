using System.Net;
using Inventario.IntegrationTests.Infrastructure;
namespace Inventario.IntegrationTests.Security
{
    [Collection(ApiTestGroup.Name)]
    public sealed class AuthenticationTests(ApiFixture fixture)
    {
        private static readonly object NewCategory = new { name = Unique.Name("Seguridad") };
        [Fact]
        public async Task RejectsARequestWithoutToken()
        {
            var response = await fixture.CreateAnonymousClient().GetAsync(new Uri("/api/categories", UriKind.Relative));
            var problem = await InventoryApiClient.ReadProblemAsync(response, HttpStatusCode.Unauthorized);
            Assert.Equal("No autenticado", problem.Title);
            Assert.Contains("Bearer", response.Headers.WwwAuthenticate.ToString(), StringComparison.Ordinal);
        }
        [Theory]
        [MemberData(nameof(InvalidTokens))]
        public async Task RejectsAnInvalidToken(TestToken token)
        {
            var response = await fixture.CreateClient(token).GetAsync(new Uri("/api/categories", UriKind.Relative));
            await InventoryApiClient.ReadProblemAsync(response, HttpStatusCode.Unauthorized);
        }
        [Fact]
        public async Task AReadOnlyTokenCanRead()
        {
            var response = await fixture.CreateClient(TestToken.ReadOnly).GetAsync(new Uri("/api/products", UriKind.Relative));
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
        [Theory]
        [MemberData(nameof(TokensWithoutWriteAccess))]
        public async Task WritingNeedsTheReadAndWriteScopes(TestToken token)
        {
            var api = new InventoryApiClient(fixture.CreateClient(token));
            var problem = await InventoryApiClient.ReadProblemAsync(await api.PostAsync("/api/categories", NewCategory), HttpStatusCode.Forbidden);
            Assert.Equal("Sin permiso", problem.Title);
        }
        [Fact]
        public async Task AFullAccessTokenCanWrite()
        {
            var api = new InventoryApiClient(fixture.CreateClient(TestToken.FullAccess));
            var response = await api.PostAsync("/api/categories", new { name = Unique.Name("Seguridad") });
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        }
        [Fact]
        public async Task TheHealthEndpointIsAnonymous()
        {
            var response = await fixture.CreateAnonymousClient().GetAsync(new Uri("/health", UriKind.Relative));
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
        public static TheoryData<TestToken> InvalidTokens() =>
        [
            TestToken.FullAccess with { Lifetime = TimeSpan.FromMinutes(-5) },
            TestToken.FullAccess with { Audience = "otra-api" },
            TestToken.FullAccess with { SigningKey = TestToken.UnknownKey() },
        ];
        public static TheoryData<TestToken> TokensWithoutWriteAccess() => [TestToken.ReadOnly, TestToken.WriteOnly];
    }
}
