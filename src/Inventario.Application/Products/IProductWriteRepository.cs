using Inventario.Domain.Products;
namespace Inventario.Application.Products
{
    public interface IProductWriteRepository
    {
        Task<Product?> FindByIdAsync(int id, CancellationToken cancellationToken);
        Task<bool> IsSkuTakenAsync(Product product, CancellationToken cancellationToken);
        Task<int> AddAsync(Product product, CancellationToken cancellationToken);
        Task UpdateAsync(Product product, CancellationToken cancellationToken);
    }
}
