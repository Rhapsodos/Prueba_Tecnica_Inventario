namespace Inventario.Infrastructure.Configuration
{
    public sealed class DatabaseOptions
    {
        public const string ConnectionVariable = "INVENTARIO_DB_CONNECTION";
        public const string MissingConnectionMessage =
            "Set the " + ConnectionVariable + " environment variable to the InventarioDB connection string of the InventarioApi user.";
        public string ConnectionString { get; set; } = string.Empty;
        public bool IsConfigured => !string.IsNullOrWhiteSpace(ConnectionString);
    }
}
