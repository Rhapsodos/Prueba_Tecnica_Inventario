using Inventario.Application.Abstractions;
namespace Inventario.Application.Products.Commands
{
    public sealed class UpdateProductCommandHandler(IProductWriteRepository repository, ProductRules rules)
        : ICommandHandler<UpdateProductCommand, Unit>
    {
        public async Task<Unit> HandleAsync(UpdateProductCommand command, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(command);
            var product = await rules.GetExistingAsync(command.Id, cancellationToken);
            product.Update(command.ToDetails());
            await rules.EnsureCategoryAcceptsAsync(product, cancellationToken);
            await rules.EnsureSkuIsAvailableAsync(product, cancellationToken);
            await repository.UpdateAsync(product, cancellationToken);

            return Unit.Value;
        }
    }
}
