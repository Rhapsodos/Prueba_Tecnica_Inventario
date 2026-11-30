using FluentValidation;
using Inventario.Application.Validation;
using Inventario.Domain.Products;
namespace Inventario.Application.Products
{
    public static class ProductValidationRules
    {
        public static IRuleBuilderOptions<T, string> ProductSku<T>(this IRuleBuilder<T, string> rule) =>
            rule.RequiredText(Product.SkuMaxLength, "El SKU");
        public static IRuleBuilderOptions<T, string> ProductName<T>(this IRuleBuilder<T, string> rule) =>
            rule.RequiredText(Product.NameMaxLength, "El nombre");
        public static IRuleBuilderOptions<T, string?> ProductDescription<T>(this IRuleBuilder<T, string?> rule) =>
            rule.OptionalText(Product.DescriptionMaxLength, "La descripción");
        public static IRuleBuilderOptions<T, decimal> UnitPrice<T>(this IRuleBuilder<T, decimal> rule) =>
            rule
                .GreaterThanOrEqualTo(0).WithMessage("El precio unitario no puede ser negativo.")
                .PrecisionScale(18, 2, ignoreTrailingZeros: true).WithMessage("El precio unitario admite como máximo 2 decimales.");
    }
}
