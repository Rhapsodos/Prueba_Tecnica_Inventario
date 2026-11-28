namespace InventarioDb.Tests.Infrastructure;

/// <summary>Absolute paths inside the repository, found by walking up to InventarioDb.sln.</summary>
public static class RepoPaths
{
    private static readonly Lazy<string> RootLazy = new(FindRoot);

    public static string Root => RootLazy.Value;

    /// <summary>Numbered, idempotent T-SQL scripts (schema, seed data, users).</summary>
    public static string Scripts => Path.Combine(Root, "database", "scripts");

    /// <summary>T-SQL tests: each file THROWs when an expectation fails.</summary>
    public static string SqlTests => Path.Combine(Root, "database", "tests");

    /// <summary>Single source of the design tokens.</summary>
    public static string DesignTokens => Path.Combine(Root, "design", "tokens.json");

    private static string FindRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "InventarioDb.sln")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName
            ?? throw new InvalidOperationException("InventarioDb.sln not found above " + AppContext.BaseDirectory);
    }
}
