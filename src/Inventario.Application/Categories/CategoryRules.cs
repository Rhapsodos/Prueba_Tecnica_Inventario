using Inventario.Application.Exceptions;
using Inventario.Domain.Categories;
namespace Inventario.Application.Categories
{
    public sealed class CategoryRules(ICategoryWriteRepository repository)
    {
        public async Task<Category> GetExistingAsync(int id, CancellationToken cancellationToken)
        {
            var category = await repository.FindByIdAsync(id, cancellationToken);

            return category ?? throw new ResourceNotFoundException(UserMessages.CategoryNotFound(id));
        }
        public async Task EnsureNameIsAvailableAsync(Category category, CancellationToken cancellationToken)
        {
            if (await repository.IsNameTakenAsync(category, cancellationToken))
            {
                throw new ResourceConflictException(UserMessages.CategoryNameTaken(category.Name));
            }
        }
        public async Task EnsureCanBeDeactivatedAsync(Category category, CancellationToken cancellationToken)
        {
            if (!category.IsActive && await repository.HasActiveProductsAsync(category, cancellationToken))
            {
                throw new ResourceConflictException(UserMessages.CategoryHasActiveProducts(category.Name));
            }
        }
    }
}
