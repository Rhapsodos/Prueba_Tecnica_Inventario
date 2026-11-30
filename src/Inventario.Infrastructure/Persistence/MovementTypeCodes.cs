using Inventario.Domain.Movements;
namespace Inventario.Infrastructure.Persistence
{
    public static class MovementTypeCodes
    {
        public const string Entry = "ENTRADA";
        public const string Exit = "SALIDA";
        public const string Adjustment = "AJUSTE";
        public static string ToDatabaseCode(MovementType type) => type switch
        {
            MovementType.Entry => Entry,
            MovementType.Exit => Exit,
            MovementType.Adjustment => Adjustment,
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown movement type."),
        };
        public static MovementType FromDatabaseCode(string code) => code switch
        {
            Entry => MovementType.Entry,
            Exit => MovementType.Exit,
            Adjustment => MovementType.Adjustment,
            _ => throw new ArgumentOutOfRangeException(nameof(code), code, "Unknown movement code."),
        };
    }
}
