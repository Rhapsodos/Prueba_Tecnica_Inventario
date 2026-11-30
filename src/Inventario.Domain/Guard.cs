namespace Inventario.Domain
{
    public static class Guard
    {
        public static string RequiredText(string? value, int maxLength, string fieldName)
        {
            var text = value?.Trim();
            if (string.IsNullOrEmpty(text))
            {
                throw new DomainRuleException(DomainMessages.Required(fieldName));
            }

            return MaxLength(text, maxLength, fieldName);
        }
        public static string? OptionalText(string? value, int maxLength, string fieldName)
        {
            var text = value?.Trim();

            return string.IsNullOrEmpty(text) ? null : MaxLength(text, maxLength, fieldName);
        }
        public static int Positive(int value, string fieldName) =>
            value > 0 ? value : throw new DomainRuleException(DomainMessages.MustBePositive(fieldName));
        public static int NotNegative(int value, string fieldName) =>
            value >= 0 ? value : throw new DomainRuleException(DomainMessages.MustNotBeNegative(fieldName));
        public static decimal Money(decimal value, string fieldName)
        {
            if (value < 0)
            {
                throw new DomainRuleException(DomainMessages.MustNotBeNegative(fieldName));
            }

            return decimal.Round(value, 2) == value ? value : throw new DomainRuleException(DomainMessages.TooManyDecimals(fieldName));
        }
        private static string MaxLength(string text, int maxLength, string fieldName) =>
            text.Length <= maxLength ? text : throw new DomainRuleException(DomainMessages.TooLong(fieldName, maxLength));
    }
}
