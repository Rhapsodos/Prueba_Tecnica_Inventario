using Inventario.Application.Abstractions;
namespace Inventario.Application.Products.Commands
{
    public sealed class DeleteProductCommandHandler(IProductWriteRepository repository, ProductRules rules)
        : ICommandHandler<DeleteProductCommand, Unit>
    {
        public async Task<Unit> HandleAsync(DeleteProductCommand command, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(command);
            var product = await rules.GetExistingAsync(command.Id, cancellationToken);
            if (!product.IsActive)
            {
                return Unit.Value;
            }
            product.Deactivate();
            await repository.UpdateAsync(product, cancellationToken);

            return Unit.Value;
        }
    }
}
