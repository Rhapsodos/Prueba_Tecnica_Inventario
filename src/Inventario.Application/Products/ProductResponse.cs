namespace Inventario.Application.Products
{
    public sealed record ProductResponse(
        int Id,
        string Sku,
        string Name,
        string? Description,
        int CategoryId,
        string CategoryName,
        decimal UnitPrice,
        int CurrentStock,
        int MinimumStock,
        bool IsBelowMinimumStock,
        bool IsActive,
        DateTime CreatedAt,
        DateTime? UpdatedAt);
}
