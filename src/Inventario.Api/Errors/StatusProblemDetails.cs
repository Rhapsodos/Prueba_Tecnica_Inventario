namespace Inventario.Api.Errors
{
    public static class StatusProblemDetails
    {
        private static readonly Dictionary<int, (string Title, string Detail)> Messages = new()
        {
            [StatusCodes.Status401Unauthorized] = ("No autenticado", "Envíe un token de acceso OAuth2 válido en la cabecera Authorization: Bearer <token>."),
            [StatusCodes.Status403Forbidden] = ("Sin permiso", "El token de acceso no tiene el scope necesario para esta operación."),
            [StatusCodes.Status404NotFound] = ("Recurso no encontrado", "La ruta solicitada no existe."),
        };
        public static void Customize(ProblemDetailsContext context)
        {
            ArgumentNullException.ThrowIfNull(context);
            var problem = context.ProblemDetails;
            if (problem.Detail is not null || !Messages.TryGetValue(problem.Status ?? 0, out var message))
            {
                return;
            }
            problem.Title = message.Title;
            problem.Detail = message.Detail;
        }
    }
}
