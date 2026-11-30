using System.Text.Json;
using InventarioDb.Tests.Infrastructure;
namespace Inventario.IntegrationTests.Deployment
{
    public sealed class DeploymentAssetsTests
    {
        private static readonly string Compose = Read("docker-compose.yml");
        private static readonly string[] DeploymentVariables =
            ["API_PORT", "KEYCLOAK_PORT", "KEYCLOAK_ADMIN_PASSWORD", "INVENTARIO_CLIENT_SECRET", "INVENTARIO_READER_SECRET"];
        [Fact]
        public void TheDockerfileBuildsLockedAndRunsWithoutRoot()
        {
            var dockerfile = Read("Dockerfile");
            Assert.Contains("FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build", dockerfile, StringComparison.Ordinal);
            Assert.Contains("FROM mcr.microsoft.com/dotnet/aspnet:10.0", dockerfile, StringComparison.Ordinal);
            Assert.Contains("--locked-mode", dockerfile, StringComparison.Ordinal);
            Assert.Contains("USER $APP_UID", dockerfile, StringComparison.Ordinal);
            Assert.Contains("Inventario.Api.dll", dockerfile, StringComparison.Ordinal);
        }
        [Fact]
        public void TheBuildContextLeavesOutSecretsAndBuildOutput()
        {
            var ignored = Read(".dockerignore").Split('\n').Select(line => line.Trim()).ToList();
            Assert.Contains(".env", ignored);
            Assert.Contains("**/bin", ignored);
            Assert.Contains("**/obj", ignored);
        }
        [Fact]
        public void ComposeStartsTheApiAfterTheDatabaseAndTheAuthorizationServer()
        {
            Assert.Matches(@"(?m)^  keycloak:\s*$", Compose);
            Assert.Matches(@"(?m)^  api:\s*$", Compose);
            Assert.Contains("condition: service_completed_successfully", Compose, StringComparison.Ordinal);
            Assert.Contains("condition: service_healthy", Compose, StringComparison.Ordinal);
            Assert.Contains("--import-realm", Compose, StringComparison.Ordinal);
            Assert.Contains("INVENTARIO_AUTH_AUTHORITY", Compose, StringComparison.Ordinal);
        }
        [Fact]
        public void TheApiContainerConnectsAsTheLimitedUser()
        {
            Assert.Contains("User Id=InventarioApi;Password=${APP_DB_PASSWORD", Compose, StringComparison.Ordinal);
            Assert.DoesNotContain("User Id=sa", Compose, StringComparison.OrdinalIgnoreCase);
        }
        [Fact]
        public void ComposeAndTheRealmTakeEverySecretFromTheEnvironment()
        {
            var realm = Read("keycloak", "realm-inventario.json");
            var secrets = EnvExample().Where(entry => entry.Key.Contains("PASSWORD", StringComparison.Ordinal)
                || entry.Key.Contains("SECRET", StringComparison.Ordinal)).ToList();
            Assert.NotEmpty(secrets);
            Assert.All(secrets, entry => Assert.DoesNotContain(entry.Value, Compose + realm, StringComparison.Ordinal));
            Assert.Contains("${INVENTARIO_CLIENT_SECRET}", realm, StringComparison.Ordinal);
            Assert.Contains("${INVENTARIO_READER_SECRET}", realm, StringComparison.Ordinal);
        }
        [Fact]
        public void TheRealmDefinesBothClientsWithTheirScopesAndAudience()
        {
            using var realm = JsonDocument.Parse(Read("keycloak", "realm-inventario.json"));
            var clients = realm.RootElement.GetProperty("clients").EnumerateArray()
                .ToDictionary(client => client.GetProperty("clientId").GetString()!, ClientScopes, StringComparer.Ordinal);
            Assert.Equal(["inventario-api-audience", "inventario.read", "inventario.write"], clients["inventario-client"].Order());
            Assert.Equal(["inventario-api-audience", "inventario.read"], clients["inventario-reader"].Order());
            Assert.Contains("\"included.custom.audience\": \"inventario-api\"", Read("keycloak", "realm-inventario.json"), StringComparison.Ordinal);
        }
        [Fact]
        public void TheEnvironmentExampleDefinesTheDeploymentVariables()
        {
            var keys = EnvExample().Keys;
            Assert.All(DeploymentVariables, key => Assert.Contains(key, keys));
        }
        private static IEnumerable<string> ClientScopes(JsonElement client) =>
            client.GetProperty("defaultClientScopes").EnumerateArray().Select(scope => scope.GetString()!);
        private static Dictionary<string, string> EnvExample() =>
            Read(".env.example")
                .Split('\n')
                .Select(line => line.Trim())
                .Where(line => line.Length > 0 && !line.StartsWith('#') && line.Contains('=', StringComparison.Ordinal))
                .Select(line => line.Split('=', 2))
                .ToDictionary(pair => pair[0], pair => pair[1], StringComparer.Ordinal);
        private static string Read(params string[] parts) => File.ReadAllText(Path.Combine([RepoPaths.Root, .. parts]));
    }
}
