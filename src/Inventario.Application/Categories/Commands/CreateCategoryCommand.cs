using Inventario.Domain.Categories;
namespace Inventario.Application.Categories.Commands
{
    public sealed record CreateCategoryCommand(string Name, string? Description)
    {
        public CategoryDetails ToDetails() => new(Name, Description, IsActive: true);
    }
}
