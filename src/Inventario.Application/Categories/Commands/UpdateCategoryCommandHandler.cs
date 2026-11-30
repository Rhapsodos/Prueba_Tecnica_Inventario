using Inventario.Application.Abstractions;
namespace Inventario.Application.Categories.Commands
{
    public sealed class UpdateCategoryCommandHandler(ICategoryWriteRepository repository, CategoryRules rules)
        : ICommandHandler<UpdateCategoryCommand, Unit>
    {
        public async Task<Unit> HandleAsync(UpdateCategoryCommand command, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(command);
            var category = await rules.GetExistingAsync(command.Id, cancellationToken);
            category.Update(command.ToDetails());
            await rules.EnsureNameIsAvailableAsync(category, cancellationToken);
            await rules.EnsureCanBeDeactivatedAsync(category, cancellationToken);
            await repository.UpdateAsync(category, cancellationToken);

            return Unit.Value;
        }
    }
}
