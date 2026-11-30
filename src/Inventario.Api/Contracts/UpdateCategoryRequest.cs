using Inventario.Application.Categories.Commands;
namespace Inventario.Api.Contracts
{
    public sealed class UpdateCategoryRequest
    {
        public string Name { get; init; } = string.Empty;
        public string? Description { get; init; }
        public bool IsActive { get; init; } = true;
        public UpdateCategoryCommand ToCommand(int id) => new(id, Name, Description, IsActive);
    }
}
