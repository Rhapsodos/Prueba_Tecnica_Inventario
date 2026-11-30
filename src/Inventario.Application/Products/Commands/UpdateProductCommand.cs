using Inventario.Domain.Products;
namespace Inventario.Application.Products.Commands
{
    public sealed record UpdateProductCommand(
        int Id,
        string Sku,
        string Name,
        string? Description,
        int CategoryId,
        decimal UnitPrice,
        int MinimumStock,
        bool IsActive)
    {
        public ProductDetails ToDetails() => new(Sku, Name, Description, CategoryId, UnitPrice, MinimumStock, IsActive);
    }
}
