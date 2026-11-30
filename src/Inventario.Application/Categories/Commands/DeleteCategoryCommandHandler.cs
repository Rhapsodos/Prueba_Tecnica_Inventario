using Inventario.Application.Abstractions;
namespace Inventario.Application.Categories.Commands
{
    public sealed class DeleteCategoryCommandHandler(ICategoryWriteRepository repository, CategoryRules rules)
        : ICommandHandler<DeleteCategoryCommand, Unit>
    {
        public async Task<Unit> HandleAsync(DeleteCategoryCommand command, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(command);
            var category = await rules.GetExistingAsync(command.Id, cancellationToken);
            if (!category.IsActive)
            {
                return Unit.Value;
            }
            category.Deactivate();
            await rules.EnsureCanBeDeactivatedAsync(category, cancellationToken);
            await repository.UpdateAsync(category, cancellationToken);

            return Unit.Value;
        }
    }
}
