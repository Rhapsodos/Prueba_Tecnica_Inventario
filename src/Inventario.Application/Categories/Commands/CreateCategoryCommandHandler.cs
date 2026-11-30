using Inventario.Application.Abstractions;
using Inventario.Domain.Categories;
namespace Inventario.Application.Categories.Commands
{
    public sealed class CreateCategoryCommandHandler(ICategoryWriteRepository repository, CategoryRules rules)
        : ICommandHandler<CreateCategoryCommand, int>
    {
        public async Task<int> HandleAsync(CreateCategoryCommand command, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(command);
            var category = Category.Create(command.ToDetails());
            await rules.EnsureNameIsAvailableAsync(category, cancellationToken);

            return await repository.AddAsync(category, cancellationToken);
        }
    }
}
