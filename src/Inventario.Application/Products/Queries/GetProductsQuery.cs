namespace Inventario.Application.Products.Queries
{
    public sealed record GetProductsQuery(
        int Page,
        int PageSize,
        int? CategoryId,
        string? Search,
        bool IncludeInactive,
        bool BelowMinimumStockOnly)
    {
        public const int MaxPageSize = 100;
        public int SafePage => Math.Max(Page, 1);
        public int SafePageSize => Math.Clamp(PageSize, 1, MaxPageSize);
        public int ItemsToSkip => (SafePage - 1) * SafePageSize;
    }
}
