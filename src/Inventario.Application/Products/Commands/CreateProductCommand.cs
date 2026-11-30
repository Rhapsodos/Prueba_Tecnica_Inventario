using Inventario.Domain.Products;
namespace Inventario.Application.Products.Commands
{
    public sealed record CreateProductCommand(
        string Sku,
        string Name,
        string? Description,
        int CategoryId,
        decimal UnitPrice,
        int MinimumStock)
    {
        public ProductDetails ToDetails() => new(Sku, Name, Description, CategoryId, UnitPrice, MinimumStock, IsActive: true);
    }
}
