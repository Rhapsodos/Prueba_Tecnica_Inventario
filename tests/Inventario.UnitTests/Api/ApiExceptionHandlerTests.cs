using Inventario.Api.Errors;
using Inventario.Application.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
namespace Inventario.UnitTests.Api
{
    public sealed class ApiExceptionHandlerTests
    {
        private readonly IProblemDetailsService problemDetails = Substitute.For<IProblemDetailsService>();
        private readonly ApiExceptionHandler handler;
        public ApiExceptionHandlerTests()
        {
            handler = new ApiExceptionHandler(problemDetails, NullLogger<ApiExceptionHandler>.Instance);
            problemDetails.TryWriteAsync(Arg.Any<ProblemDetailsContext>()).Returns(true);
        }
        [Theory]
        [InlineData(typeof(ResourceNotFoundException), 404)]
        [InlineData(typeof(ResourceConflictException), 409)]
        [InlineData(typeof(BusinessRuleException), 422)]
        [InlineData(typeof(InvalidOperationException), 500)]
        public async Task WritesAProblemWithTheMappedStatus(Type exceptionType, int status)
        {
            var httpContext = new DefaultHttpContext();
            var exception = (Exception)Activator.CreateInstance(exceptionType, "mensaje")!;
            var handled = await handler.TryHandleAsync(httpContext, exception, CancellationToken.None);
            Assert.True(handled);
            Assert.Equal(status, httpContext.Response.StatusCode);
            await problemDetails.Received(1).TryWriteAsync(Arg.Is<ProblemDetailsContext>(context => context.ProblemDetails.Status == status));
        }
    }
}
