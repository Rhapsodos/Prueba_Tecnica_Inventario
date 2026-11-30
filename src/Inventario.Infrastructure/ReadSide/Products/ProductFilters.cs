using Inventario.Application.Products.Queries;
namespace Inventario.Infrastructure.ReadSide.Products
{
    public static class ProductFilters
    {
        public static IQueryable<ProductRow> ApplyFilters(this IQueryable<ProductRow> rows, GetProductsQuery query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var search = query.Search?.Trim();
            if (!query.IncludeInactive)
            {
                rows = rows.Where(row => row.Product.IsActive);
            }
            if (query.CategoryId is { } categoryId)
            {
                rows = rows.Where(row => row.Product.CategoryId == categoryId);
            }
            if (query.BelowMinimumStockOnly)
            {
                rows = rows.Where(row => row.Product.CurrentStock < row.Product.MinimumStock);
            }

            return string.IsNullOrEmpty(search)
                ? rows
                : rows.Where(row => row.Product.Name.Contains(search) || row.Product.Sku.Contains(search));
        }
    }
}
