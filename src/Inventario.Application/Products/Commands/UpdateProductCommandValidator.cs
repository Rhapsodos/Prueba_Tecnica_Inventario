using FluentValidation;
using Inventario.Application.Validation;
namespace Inventario.Application.Products.Commands
{
    public sealed class UpdateProductCommandValidator : AbstractValidator<UpdateProductCommand>
    {
        public UpdateProductCommandValidator()
        {
            RuleFor(command => command.Id).ValidId("El Id");
            RuleFor(command => command.Sku).ProductSku();
            RuleFor(command => command.Name).ProductName();
            RuleFor(command => command.Description).ProductDescription();
            RuleFor(command => command.CategoryId).ValidId("La categoría");
            RuleFor(command => command.UnitPrice).UnitPrice();
            RuleFor(command => command.MinimumStock).NotNegative("El stock mínimo");
        }
    }
}
