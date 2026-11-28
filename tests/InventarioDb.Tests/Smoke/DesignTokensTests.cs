using System.Text.Json;
using InventarioDb.Tests.Infrastructure;

namespace InventarioDb.Tests.Smoke;

public class DesignTokensTests
{
    [Fact]
    public void TokensHoldTheBriefPalette()
    {
        using var tokens = JsonDocument.Parse(File.ReadAllText(RepoPaths.DesignTokens));
        var color = tokens.RootElement.GetProperty("color");

        Assert.Equal("#1f2937", color.GetProperty("primary").GetString());
        Assert.Equal("#3b82f6", color.GetProperty("accent").GetString());
    }

    [Fact]
    public void CssTokensMatchJsonTokens()
    {
        var css = File.ReadAllText(Path.Combine(RepoPaths.Root, "design", "tokens.css"));

        Assert.Contains("--color-primary: #1f2937;", css, StringComparison.Ordinal);
        Assert.Contains("--color-accent: #3b82f6;", css, StringComparison.Ordinal);
    }

    [Fact]
    public void FirstScreenShowsNameAndOneLinerWithTokens()
    {
        var html = File.ReadAllText(Path.Combine(RepoPaths.Root, "docs", "index.html"));

        Assert.Contains("Base de Datos de Inventario", html, StringComparison.Ordinal);
        Assert.Contains("lista para que una API REST en .NET la consuma", html, StringComparison.Ordinal);
        Assert.Contains("../design/tokens.css", html, StringComparison.Ordinal);
        Assert.DoesNotContain("#1f2937", html, StringComparison.OrdinalIgnoreCase);
    }
}
