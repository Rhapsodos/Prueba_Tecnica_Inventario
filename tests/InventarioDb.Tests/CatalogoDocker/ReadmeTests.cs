using InventarioDb.Tests.Infrastructure;

namespace InventarioDb.Tests.CatalogoDocker;

/// <summary>The README explains how to start the database and connect from .NET.</summary>
public class ReadmeTests
{
    [Theory]
    [InlineData("docker compose up")]
    [InlineData("docker compose down -v")]
    [InlineData("InventarioApi")]
    [InlineData("Database=InventarioDB")]
    [InlineData("APP_DB_PASSWORD")]
    public void ReadmeMentions(string text) =>
        Assert.Contains(text, File.ReadAllText(Path.Combine(RepoPaths.Root, "README.md")), StringComparison.Ordinal);
}
