using FluentValidation;
namespace Inventario.Application.Categories.Commands
{
    public sealed class CreateCategoryCommandValidator : AbstractValidator<CreateCategoryCommand>
    {
        public CreateCategoryCommandValidator()
        {
            RuleFor(command => command.Name).CategoryName();
            RuleFor(command => command.Description).CategoryDescription();
        }
    }
}
