namespace Inventario.IntegrationTests.Infrastructure
{
    public static class Unique
    {
        public static string Name(string prefix) => $"{prefix} {Suffix()}";
        public static string Sku() => $"TST-{Suffix()}";
        private static string Suffix() => Guid.NewGuid().ToString("N")[..10].ToUpperInvariant();
    }
}
