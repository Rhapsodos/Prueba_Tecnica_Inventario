using Inventario.Api.Errors;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
namespace Inventario.UnitTests.Api
{
    public sealed class StatusProblemDetailsTests
    {
        [Theory]
        [InlineData(401, "No autenticado")]
        [InlineData(403, "Sin permiso")]
        [InlineData(404, "Recurso no encontrado")]
        public void ExplainsEmptyStatusResponsesInSpanish(int status, string title)
        {
            var context = ContextFor(new ProblemDetails { Status = status, Title = "Unauthorized" });
            StatusProblemDetails.Customize(context);
            Assert.Equal(title, context.ProblemDetails.Title);
            Assert.False(string.IsNullOrWhiteSpace(context.ProblemDetails.Detail));
        }
        [Fact]
        public void KeepsAProblemThatAlreadyHasADetail()
        {
            var context = ContextFor(new ProblemDetails { Status = 404, Title = "Recurso no encontrado", Detail = "No existe el producto con Id 9." });
            StatusProblemDetails.Customize(context);
            Assert.Equal("No existe el producto con Id 9.", context.ProblemDetails.Detail);
        }
        private static ProblemDetailsContext ContextFor(ProblemDetails problem) =>
            new() { HttpContext = new DefaultHttpContext(), ProblemDetails = problem };
    }
}
