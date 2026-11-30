using FluentValidation;
namespace Inventario.Application.Validation
{
    public static class ValidationRules
    {
        public static IRuleBuilderOptions<T, string> RequiredText<T>(this IRuleBuilder<T, string> rule, int maxLength, string fieldLabel) =>
            rule
                .Must(value => !string.IsNullOrWhiteSpace(value)).WithMessage($"{fieldLabel} es obligatorio.")
                .MaximumLength(maxLength).WithMessage($"{fieldLabel} no puede superar {maxLength} caracteres.");
        public static IRuleBuilderOptions<T, string?> OptionalText<T>(this IRuleBuilder<T, string?> rule, int maxLength, string fieldLabel) =>
            rule.MaximumLength(maxLength).WithMessage($"{fieldLabel} no puede superar {maxLength} caracteres.");
        public static IRuleBuilderOptions<T, int> ValidId<T>(this IRuleBuilder<T, int> rule, string fieldLabel) =>
            rule.GreaterThan(0).WithMessage($"{fieldLabel} debe ser mayor que 0.");
        public static IRuleBuilderOptions<T, int> NotNegative<T>(this IRuleBuilder<T, int> rule, string fieldLabel) =>
            rule.GreaterThanOrEqualTo(0).WithMessage($"{fieldLabel} no puede ser negativo.");
    }
}
