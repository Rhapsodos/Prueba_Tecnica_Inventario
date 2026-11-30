using FluentValidation;
using Inventario.Application.Validation;
namespace Inventario.Application.Categories.Commands
{
    public sealed class UpdateCategoryCommandValidator : AbstractValidator<UpdateCategoryCommand>
    {
        public UpdateCategoryCommandValidator()
        {
            RuleFor(command => command.Id).ValidId("El Id");
            RuleFor(command => command.Name).CategoryName();
            RuleFor(command => command.Description).CategoryDescription();
        }
    }
}
