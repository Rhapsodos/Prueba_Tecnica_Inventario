using Inventario.Api.Errors;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Routing;
namespace Inventario.UnitTests.Api
{
    public sealed class InvalidModelStateResponseTests
    {
        [Fact]
        public void ReturnsASpanishProblemWithOneEntryPerInvalidField()
        {
            var modelState = new ModelStateDictionary();
            modelState.AddModelError("$.unitPrice", "The JSON value could not be converted.");
            modelState.SetModelValue("name", "Maceta", "Maceta");
            var context = new ActionContext(new DefaultHttpContext(), new RouteData(), new ActionDescriptor(), modelState);
            var result = Assert.IsType<BadRequestObjectResult>(InvalidModelStateResponse.Create(context));
            var problem = Assert.IsType<ValidationProblemDetails>(result.Value);
            Assert.Equal("La solicitud no es válida.", problem.Title);
            Assert.Equal(["unitPrice"], problem.Errors.Keys);
            Assert.Equal(["El valor no tiene el formato esperado."], problem.Errors["unitPrice"]);
            Assert.Contains("application/problem+json", result.ContentTypes);
        }
    }
}
