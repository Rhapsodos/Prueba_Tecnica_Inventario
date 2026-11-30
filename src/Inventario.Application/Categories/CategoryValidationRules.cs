using FluentValidation;
using Inventario.Application.Validation;
using Inventario.Domain.Categories;
namespace Inventario.Application.Categories
{
    public static class CategoryValidationRules
    {
        public static IRuleBuilderOptions<T, string> CategoryName<T>(this IRuleBuilder<T, string> rule) =>
            rule.RequiredText(Category.NameMaxLength, "El nombre");
        public static IRuleBuilderOptions<T, string?> CategoryDescription<T>(this IRuleBuilder<T, string?> rule) =>
            rule.OptionalText(Category.DescriptionMaxLength, "La descripción");
    }
}
