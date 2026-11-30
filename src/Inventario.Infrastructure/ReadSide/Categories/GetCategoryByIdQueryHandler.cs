using Inventario.Application;
using Inventario.Application.Abstractions;
using Inventario.Application.Categories;
using Inventario.Application.Categories.Queries;
using Inventario.Application.Exceptions;
using Microsoft.EntityFrameworkCore;
namespace Inventario.Infrastructure.ReadSide.Categories
{
    public sealed class GetCategoryByIdQueryHandler(InventoryReadDbContext database)
        : IQueryHandler<GetCategoryByIdQuery, CategoryResponse>
    {
        public async Task<CategoryResponse> HandleAsync(GetCategoryByIdQuery query, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(query);
            var category = await database.Categories
                .Where(category => category.Id == query.Id)
                .Select(CategoryProjection.ToResponse)
                .SingleOrDefaultAsync(cancellationToken);

            return category ?? throw new ResourceNotFoundException(UserMessages.CategoryNotFound(query.Id));
        }
    }
}
