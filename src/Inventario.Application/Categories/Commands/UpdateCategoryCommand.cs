using Inventario.Domain.Categories;
namespace Inventario.Application.Categories.Commands
{
    public sealed record UpdateCategoryCommand(int Id, string Name, string? Description, bool IsActive)
    {
        public CategoryDetails ToDetails() => new(Name, Description, IsActive);
    }
}
