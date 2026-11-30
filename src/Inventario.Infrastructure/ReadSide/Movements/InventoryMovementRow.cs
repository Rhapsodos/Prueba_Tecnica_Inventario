using System.Linq.Expressions;
using Inventario.Application.Movements;
using Inventario.Domain.Movements;
namespace Inventario.Infrastructure.ReadSide.Movements
{
    public sealed class InventoryMovementRow
    {
        public static readonly Expression<Func<InventoryMovementRow, InventoryMovementResponse>> ToResponse = row =>
            new InventoryMovementResponse(
                row.Movement.Id,
                row.Movement.ProductId,
                row.ProductSku,
                row.Movement.Type,
                row.Movement.Quantity,
                row.Movement.ResultingStock - row.Movement.PreviousStock,
                row.Movement.PreviousStock,
                row.Movement.ResultingStock,
                row.Movement.Reason,
                row.Movement.Reference,
                row.Movement.User,
                row.Movement.Date);
        public required InventoryMovement Movement { get; init; }
        public required string ProductSku { get; init; }
    }
}
