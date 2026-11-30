using Inventario.Application.Abstractions;
using Inventario.Domain.Products;
namespace Inventario.Application.Products.Commands
{
    public sealed class CreateProductCommandHandler(IProductWriteRepository repository, ProductRules rules)
        : ICommandHandler<CreateProductCommand, int>
    {
        public async Task<int> HandleAsync(CreateProductCommand command, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(command);
            var product = Product.Create(command.ToDetails());
            await rules.EnsureCategoryAcceptsAsync(product, cancellationToken);
            await rules.EnsureSkuIsAvailableAsync(product, cancellationToken);

            return await repository.AddAsync(product, cancellationToken);
        }
    }
}
