using Inventario.Domain.Categories;
namespace Inventario.Application.Categories
{
    public interface ICategoryWriteRepository
    {
        Task<Category?> FindByIdAsync(int id, CancellationToken cancellationToken);
        Task<bool> IsNameTakenAsync(Category category, CancellationToken cancellationToken);
        Task<bool> HasActiveProductsAsync(Category category, CancellationToken cancellationToken);
        Task<int> AddAsync(Category category, CancellationToken cancellationToken);
        Task UpdateAsync(Category category, CancellationToken cancellationToken);
    }
}
