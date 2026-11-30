using System.Net;
using System.Text.Json;
using Inventario.IntegrationTests.Infrastructure;
namespace Inventario.IntegrationTests.Documentation
{
    [Collection(ApiTestGroup.Name)]
    public sealed class SwaggerDocumentTests(ApiFixture fixture)
    {
        [Fact]
        public async Task DescribesTheOAuth2ClientCredentialsFlow()
        {
            using var document = await LoadDocumentAsync();
            var flow = document.RootElement.GetProperty("components").GetProperty("securitySchemes").GetProperty("oauth2")
                .GetProperty("flows").GetProperty("clientCredentials");
            Assert.Equal(InventoryApiSettings.TokenUrl, flow.GetProperty("tokenUrl").GetString());
            Assert.True(flow.GetProperty("scopes").TryGetProperty(TestTokens.WriteScope, out _));
        }
        [Fact]
        public async Task EveryOperationIsDocumentedAndProtected()
        {
            using var document = await LoadDocumentAsync();
            var operations = Operations(document).ToList();
            Assert.Equal(13, operations.Count);
            Assert.All(operations, operation =>
            {
                Assert.False(string.IsNullOrWhiteSpace(operation.Value.GetProperty("summary").GetString()), operation.Key);
                Assert.True(operation.Value.GetProperty("responses").TryGetProperty("401", out _), operation.Key);
                Assert.True(operation.Value.TryGetProperty("security", out _), operation.Key);
            });
        }
        private static IEnumerable<KeyValuePair<string, JsonElement>> Operations(JsonDocument document) =>
            document.RootElement.GetProperty("paths").EnumerateObject()
                .SelectMany(path => path.Value.EnumerateObject()
                    .Select(operation => KeyValuePair.Create($"{operation.Name} {path.Name}", operation.Value)));
        private async Task<JsonDocument> LoadDocumentAsync()
        {
            var response = await fixture.CreateAnonymousClient().GetAsync(new Uri("/swagger/v1/swagger.json", UriKind.Relative));
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            return await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        }
    }
}
