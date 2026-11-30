using System.Text.Json;
using Inventario.Application.Exceptions;
using Inventario.Domain;
using Microsoft.AspNetCore.Mvc;
namespace Inventario.Api.Errors
{
    public static class ProblemDetailsMapper
    {
        public const string UnexpectedErrorTitle = "Error inesperado";
        public static ProblemDetails FromException(Exception exception) => exception switch
        {
            RequestValidationException validation => ValidationProblem(validation),
            ResourceNotFoundException => Problem(StatusCodes.Status404NotFound, "Recurso no encontrado", exception.Message),
            ResourceConflictException => Problem(StatusCodes.Status409Conflict, "Conflicto con el estado actual", exception.Message),
            BusinessRuleException or DomainRuleException =>
                Problem(StatusCodes.Status422UnprocessableEntity, "Regla de negocio incumplida", exception.Message),
            _ => Problem(StatusCodes.Status500InternalServerError, UnexpectedErrorTitle, "Ocurrió un error inesperado. Intente de nuevo más tarde."),
        };
        public static string ToFieldName(string propertyPath) =>
            string.Join('.', propertyPath.TrimStart('$', '.').Split('.').Select(JsonNamingPolicy.CamelCase.ConvertName));
        private static ProblemDetails Problem(int status, string title, string detail) =>
            new() { Status = status, Title = title, Detail = detail };
        private static ValidationProblemDetails ValidationProblem(RequestValidationException exception) =>
            new(exception.Errors.ToDictionary(error => ToFieldName(error.Key), error => error.Value, StringComparer.Ordinal))
            {
                Status = StatusCodes.Status400BadRequest,
                Title = exception.Message,
            };
    }
}
