using Inventario.Application.Abstractions;
using Inventario.Application.Common;
using Inventario.Application.Products;
using Inventario.Application.Products.Queries;
using Microsoft.EntityFrameworkCore;
namespace Inventario.Infrastructure.ReadSide.Products
{
    public sealed class GetProductsQueryHandler(InventoryReadDbContext database)
        : IQueryHandler<GetProductsQuery, PagedResult<ProductResponse>>
    {
        public async Task<PagedResult<ProductResponse>> HandleAsync(GetProductsQuery query, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(query);
            var rows = database.ProductRows.ApplyFilters(query);
            var totalCount = await rows.CountAsync(cancellationToken);
            var items = await rows
                .OrderBy(row => row.Product.Name)
                .ThenBy(row => row.Product.Id)
                .Skip(query.ItemsToSkip)
                .Take(query.SafePageSize)
                .Select(ProductRow.ToResponse)
                .ToListAsync(cancellationToken);

            return new PagedResult<ProductResponse>(items, query.SafePage, query.SafePageSize, totalCount);
        }
    }
}
