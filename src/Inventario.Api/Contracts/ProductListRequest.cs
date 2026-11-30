using Inventario.Application.Products.Queries;
namespace Inventario.Api.Contracts
{
    public sealed class ProductListRequest
    {
        public int Page { get; init; } = 1;
        public int PageSize { get; init; } = 20;
        public int? CategoryId { get; init; }
        public string? Search { get; init; }
        public bool IncludeInactive { get; init; }
        public bool BelowMinimumStock { get; init; }
        public GetProductsQuery ToQuery() =>
            new(Page, PageSize, CategoryId, Search, IncludeInactive, BelowMinimumStock);
    }
}
