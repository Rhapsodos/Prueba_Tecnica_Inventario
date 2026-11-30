namespace Inventario.UnitTests.CleanCode
{
    public sealed record SourceCodeFile(string RelativePath, IReadOnlyList<string> Lines)
    {
        public static IReadOnlyList<SourceCodeFile> LoadProductionCode()
        {
            var sourceRoot = Path.Combine(FindRepositoryRoot(), "src");

            return Directory.EnumerateFiles(sourceRoot, "*.cs", SearchOption.AllDirectories)
                .Where(path => !IsGenerated(path))
                .Select(path => new SourceCodeFile(Path.GetRelativePath(sourceRoot, path), File.ReadAllLines(path)))
                .ToList();
        }
        public override string ToString() => RelativePath;
        private static bool IsGenerated(string path) =>
            path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
            || path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal);
        private static string FindRepositoryRoot()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "InventarioDb.sln")))
            {
                directory = directory.Parent;
            }

            return directory?.FullName ?? throw new InvalidOperationException("InventarioDb.sln was not found.");
        }
    }
}
