using System.Globalization;
namespace Inventario.Domain
{
    public static class DomainMessages
    {
        public static string Required(string fieldName) => $"El campo {fieldName} es obligatorio.";
        public static string TooLong(string fieldName, int maxLength) =>
            string.Create(CultureInfo.InvariantCulture, $"El campo {fieldName} no puede superar {maxLength} caracteres.");
        public static string MustBePositive(string fieldName) => $"El campo {fieldName} debe ser mayor que 0.";
        public static string MustNotBeNegative(string fieldName) => $"El campo {fieldName} no puede ser negativo.";
        public static string TooManyDecimals(string fieldName) => $"El campo {fieldName} admite como máximo 2 decimales.";
    }
}
