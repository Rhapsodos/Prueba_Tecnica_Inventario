using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
namespace Inventario.Api.Errors
{
    public sealed partial class ApiExceptionHandler(IProblemDetailsService problemDetailsService, ILogger<ApiExceptionHandler> logger)
        : IExceptionHandler
    {
        public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(httpContext);
            var problem = ProblemDetailsMapper.FromException(exception);
            LogWhenUnexpected(problem, exception);
            httpContext.Response.StatusCode = problem.Status ?? StatusCodes.Status500InternalServerError;

            return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
            {
                HttpContext = httpContext,
                ProblemDetails = problem,
            });
        }
        private void LogWhenUnexpected(ProblemDetails problem, Exception exception)
        {
            if (problem.Status == StatusCodes.Status500InternalServerError)
            {
                LogUnexpectedError(logger, exception);
            }
        }
        [LoggerMessage(Level = LogLevel.Error, Message = "Unexpected error while processing the request.")]
        private static partial void LogUnexpectedError(ILogger logger, Exception exception);
    }
}
