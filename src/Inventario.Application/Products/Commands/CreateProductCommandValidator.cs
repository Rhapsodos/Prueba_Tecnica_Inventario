using FluentValidation;
using Inventario.Application.Validation;
namespace Inventario.Application.Products.Commands
{
    public sealed class CreateProductCommandValidator : AbstractValidator<CreateProductCommand>
    {
        public CreateProductCommandValidator()
        {
            RuleFor(command => command.Sku).ProductSku();
            RuleFor(command => command.Name).ProductName();
            RuleFor(command => command.Description).ProductDescription();
            RuleFor(command => command.CategoryId).ValidId("La categoría");
            RuleFor(command => command.UnitPrice).UnitPrice();
            RuleFor(command => command.MinimumStock).NotNegative("El stock mínimo");
        }
    }
}
