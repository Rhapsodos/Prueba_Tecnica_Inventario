using System.Linq.Expressions;
using Inventario.Application.Categories;
using Inventario.Domain.Categories;
namespace Inventario.Infrastructure.ReadSide.Categories
{
    public static class CategoryProjection
    {
        public static readonly Expression<Func<Category, CategoryResponse>> ToResponse = category => new CategoryResponse(
            category.Id,
            category.Name,
            category.Description,
            category.IsActive,
            category.CreatedAt,
            category.UpdatedAt);
    }
}
