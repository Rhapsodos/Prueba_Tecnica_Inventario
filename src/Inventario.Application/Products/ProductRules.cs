using Inventario.Application.Categories;
using Inventario.Application.Exceptions;
using Inventario.Domain.Products;
namespace Inventario.Application.Products
{
    public sealed class ProductRules(IProductWriteRepository products, ICategoryWriteRepository categories)
    {
        public async Task<Product> GetExistingAsync(int id, CancellationToken cancellationToken)
        {
            var product = await products.FindByIdAsync(id, cancellationToken);

            return product ?? throw new ResourceNotFoundException(UserMessages.ProductNotFound(id));
        }
        public async Task EnsureSkuIsAvailableAsync(Product product, CancellationToken cancellationToken)
        {
            if (await products.IsSkuTakenAsync(product, cancellationToken))
            {
                throw new ResourceConflictException(UserMessages.ProductSkuTaken(product.Sku));
            }
        }
        public async Task EnsureCategoryAcceptsAsync(Product product, CancellationToken cancellationToken)
        {
            var category = await categories.FindByIdAsync(product.CategoryId, cancellationToken)
                ?? throw new BusinessRuleException(UserMessages.ProductCategoryNotFound(product.CategoryId));
            if (product.IsActive && !category.IsActive)
            {
                throw new BusinessRuleException(UserMessages.ProductCategoryInactive(category.Name));
            }
        }
    }
}
