using Inventario.Application.Categories.Commands;
namespace Inventario.Api.Contracts
{
    public sealed class CreateCategoryRequest
    {
        public string Name { get; init; } = string.Empty;
        public string? Description { get; init; }
        public CreateCategoryCommand ToCommand() => new(Name, Description);
    }
}
