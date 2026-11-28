using InventarioDb.Tests.Infrastructure;

namespace InventarioDb.Tests.CatalogoDocker;

/// <summary>
/// Text checks of compose, init.sh and the env files (compose itself is not run by dotnet test;
/// see the manual acceptance criteria in the spec).
/// </summary>
public class ComposeTests
{
    private static string Read(params string[] parts) =>
        File.ReadAllText(Path.Combine([RepoPaths.Root, .. parts]));

    [Fact]
    public void ComposeDeclaresDbInitVolumeAndHealthcheck()
    {
        var compose = Read("docker-compose.yml");

        Assert.Matches(@"(?m)^  db:\s*$", compose);
        Assert.Matches(@"(?m)^  init:\s*$", compose);
        Assert.Contains("inventario-datos:/var/opt/mssql", compose, StringComparison.Ordinal);
        Assert.Matches(@"(?m)^volumes:\s*\n  inventario-datos:", compose);
        Assert.Contains("healthcheck:", compose, StringComparison.Ordinal);
        Assert.Contains("condition: service_healthy", compose, StringComparison.Ordinal);
        Assert.Contains("${MSSQL_SA_PASSWORD", compose, StringComparison.Ordinal);
        Assert.Contains("${APP_DB_PASSWORD", compose, StringComparison.Ordinal);
        Assert.Contains("/database/init.sh", compose, StringComparison.Ordinal);
    }

    [Fact]
    public void ComposeHasNoLiteralPasswords()
    {
        var compose = Read("docker-compose.yml");

        foreach (var (_, value) in EnvExample().Where(kv => kv.Key.Contains("PASSWORD", StringComparison.Ordinal)))
        {
            Assert.DoesNotContain(value, compose, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void InitScriptUsesLfStopsOnErrorAndPassesAppPassword()
    {
        var init = Read("database", "init.sh");

        Assert.DoesNotContain("\r", init, StringComparison.Ordinal);
        Assert.Contains(" -b ", init, StringComparison.Ordinal);
        Assert.Contains("APP_DB_PASSWORD", init, StringComparison.Ordinal);
        Assert.Contains("InventarioDB lista.", init, StringComparison.Ordinal);
    }

    [Fact]
    public void EnvExampleDefinesEveryVariable()
    {
        var env = EnvExample();

        Assert.Contains("PORT", env.Keys);
        Assert.Contains("MSSQL_SA_PASSWORD", env.Keys);
        Assert.Contains("APP_DB_PASSWORD", env.Keys);
        Assert.All(env.Values, value => Assert.DoesNotMatch("['\"$]", value));
    }

    [Fact]
    public void GitIgnoresEnv() =>
        Assert.Matches(@"(?m)^\.env\s*$", Read(".gitignore"));

    [Fact]
    public void SqlTestsDoNotUseSqlcmdVariables()
    {
        // scripts/run-tests.* run database/tests through sqlcmd without -v.
        foreach (var file in SqlScriptRunner.OrderedFiles(RepoPaths.SqlTests))
        {
            Assert.DoesNotContain("$(", File.ReadAllText(file), StringComparison.Ordinal);
        }
    }

    private static Dictionary<string, string> EnvExample() =>
        Read(".env.example")
            .Split('\n')
            .Select(line => line.Trim())
            .Where(line => line.Length > 0 && !line.StartsWith('#') && line.Contains('=', StringComparison.Ordinal))
            .Select(line => line.Split('=', 2))
            .ToDictionary(kv => kv[0], kv => kv[1], StringComparer.Ordinal);
}
