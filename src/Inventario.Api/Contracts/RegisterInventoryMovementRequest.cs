using Inventario.Application.Movements.Commands;
using Inventario.Domain.Movements;
namespace Inventario.Api.Contracts
{
    public sealed class RegisterInventoryMovementRequest
    {
        public int ProductId { get; init; }
        public MovementType Type { get; init; }
        public int Quantity { get; init; }
        public string? Reason { get; init; }
        public string? Reference { get; init; }
        public string? User { get; init; }
        public RegisterInventoryMovementCommand ToCommand() => new(ProductId, Type, Quantity, Reason, Reference, User);
    }
}
