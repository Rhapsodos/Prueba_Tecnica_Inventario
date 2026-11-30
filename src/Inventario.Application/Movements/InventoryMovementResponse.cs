using Inventario.Domain.Movements;
namespace Inventario.Application.Movements
{
    public sealed record InventoryMovementResponse(
        long Id,
        int ProductId,
        string ProductSku,
        MovementType Type,
        int Quantity,
        int StockChange,
        int PreviousStock,
        int ResultingStock,
        string? Reason,
        string? Reference,
        string? User,
        DateTime Date);
}
