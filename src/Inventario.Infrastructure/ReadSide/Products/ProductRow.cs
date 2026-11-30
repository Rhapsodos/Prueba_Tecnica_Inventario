using System.Linq.Expressions;
using Inventario.Application.Products;
using Inventario.Domain.Products;
namespace Inventario.Infrastructure.ReadSide.Products
{
    public sealed class ProductRow
    {
        public static readonly Expression<Func<ProductRow, ProductResponse>> ToResponse = row => new ProductResponse(
            row.Product.Id,
            row.Product.Sku,
            row.Product.Name,
            row.Product.Description,
            row.Product.CategoryId,
            row.CategoryName,
            row.Product.UnitPrice,
            row.Product.CurrentStock,
            row.Product.MinimumStock,
            row.Product.CurrentStock < row.Product.MinimumStock,
            row.Product.IsActive,
            row.Product.CreatedAt,
            row.Product.UpdatedAt);
        public required Product Product { get; init; }
        public required string CategoryName { get; init; }
    }
}
