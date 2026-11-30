using Inventario.Application.Abstractions;
using Inventario.Application.Categories;
using Inventario.Application.Categories.Queries;
using Microsoft.EntityFrameworkCore;
namespace Inventario.Infrastructure.ReadSide.Categories
{
    public sealed class GetCategoriesQueryHandler(InventoryReadDbContext database)
        : IQueryHandler<GetCategoriesQuery, IReadOnlyList<CategoryResponse>>
    {
        public async Task<IReadOnlyList<CategoryResponse>> HandleAsync(GetCategoriesQuery query, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(query);

            return await database.Categories
                .Where(category => query.IncludeInactive || category.IsActive)
                .OrderBy(category => category.Name)
                .Select(CategoryProjection.ToResponse)
                .ToListAsync(cancellationToken);
        }
    }
}
