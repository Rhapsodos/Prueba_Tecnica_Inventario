using Inventario.Domain.Movements;
namespace Inventario.Application.Movements.Commands
{
    public sealed record RegisterInventoryMovementCommand(
        int ProductId,
        MovementType Type,
        int Quantity,
        string? Reason,
        string? Reference,
        string? User)
    {
        public const int ReasonMaxLength = 250;
        public const int ReferenceMaxLength = 100;
        public const int UserMaxLength = 100;
    }
}
