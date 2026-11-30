namespace Inventario.Domain.Products
{
    public sealed record ProductDetails(
        string Sku,
        string Name,
        string? Description,
        int CategoryId,
        decimal UnitPrice,
        int MinimumStock,
        bool IsActive);
}
