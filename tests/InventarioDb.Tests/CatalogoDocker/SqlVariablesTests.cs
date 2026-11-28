using InventarioDb.Tests.Infrastructure;

namespace InventarioDb.Tests.CatalogoDocker;

/// <summary>sqlcmd-style <c>$(NAME)</c> substitution used by the C# script runner.</summary>
public class SqlVariablesTests
{
    private static readonly Dictionary<string, string> Variables = new() { ["APP_DB_PASSWORD"] = "Clave_123!" };

    [Fact]
    public void ReplacesKnownVariable() =>
        Assert.Equal(
            "DECLARE @clave NVARCHAR(128) = N'Clave_123!';",
            SqlScriptRunner.ApplyVariables("DECLARE @clave NVARCHAR(128) = N'$(APP_DB_PASSWORD)';", Variables));

    [Fact]
    public void LeavesUnknownVariableAsIs() =>
        Assert.Equal("PRINT '$(OTRA)';", SqlScriptRunner.ApplyVariables("PRINT '$(OTRA)';", Variables));

    [Fact]
    public void LeavesScriptWithoutVariablesUnchanged()
    {
        const string script = "SELECT 1;\nGO\n";

        Assert.Equal(script, SqlScriptRunner.ApplyVariables(script, Variables));
        Assert.Equal(script, SqlScriptRunner.ApplyVariables(script, null));
    }
}
