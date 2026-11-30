using Inventario.Application.Products.Queries;
namespace Inventario.UnitTests.Application.Products
{
    public sealed class GetProductsQueryTests
    {
        [Theory]
        [InlineData(1, 20, 1, 20, 0)]
        [InlineData(3, 10, 3, 10, 20)]
        [InlineData(0, 0, 1, 1, 0)]
        [InlineData(-5, 500, 1, 100, 0)]
        public void KeepsPagingWithinLimits(int page, int pageSize, int expectedPage, int expectedPageSize, int expectedSkip)
        {
            var query = new GetProductsQuery(page, pageSize, CategoryId: null, Search: null, IncludeInactive: false, BelowMinimumStockOnly: false);
            Assert.Equal(expectedPage, query.SafePage);
            Assert.Equal(expectedPageSize, query.SafePageSize);
            Assert.Equal(expectedSkip, query.ItemsToSkip);
        }
    }
}
