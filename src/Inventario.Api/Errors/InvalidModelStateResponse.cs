using Inventario.Application;
using Microsoft.AspNetCore.Mvc;
namespace Inventario.Api.Errors
{
    public static class InvalidModelStateResponse
    {
        private const string InvalidValueMessage = "El valor no tiene el formato esperado.";
        public static IActionResult Create(ActionContext context)
        {
            ArgumentNullException.ThrowIfNull(context);
            var errors = context.ModelState
                .Where(entry => entry.Value?.Errors.Count > 0)
                .ToDictionary(entry => ProblemDetailsMapper.ToFieldName(entry.Key), _ => new[] { InvalidValueMessage }, StringComparer.Ordinal);
            var problem = new ValidationProblemDetails(errors)
            {
                Status = StatusCodes.Status400BadRequest,
                Title = UserMessages.InvalidRequest,
            };

            return new BadRequestObjectResult(problem) { ContentTypes = { "application/problem+json" } };
        }
    }
}
