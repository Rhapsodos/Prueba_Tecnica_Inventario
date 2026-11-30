using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;
namespace Inventario.Api.Documentation
{
    public sealed class AuthorizeOperationFilter : IOperationFilter
    {
        public void Apply(OpenApiOperation operation, OperationFilterContext context)
        {
            ArgumentNullException.ThrowIfNull(operation);
            ArgumentNullException.ThrowIfNull(context);
            operation.Responses ??= new OpenApiResponses();
            operation.Responses.TryAdd("401", new OpenApiResponse { Description = "Missing, expired or invalid access token." });
            operation.Responses.TryAdd("403", new OpenApiResponse { Description = "The access token lacks a required scope." });
            operation.Security =
            [
                new OpenApiSecurityRequirement
                {
                    [new OpenApiSecuritySchemeReference(SwaggerGenOptionsSetup.SchemeName, context.Document)] = RequiredScopes(context),
                },
            ];
        }
        private static List<string> RequiredScopes(OperationFilterContext context) =>
            (context.MethodInfo.DeclaringType?.GetCustomAttributes(true) ?? [])
                .Concat(context.MethodInfo.GetCustomAttributes(true))
                .OfType<AuthorizeAttribute>()
                .Select(attribute => attribute.Policy)
                .OfType<string>()
                .Distinct(StringComparer.Ordinal)
                .ToList();
    }
}
