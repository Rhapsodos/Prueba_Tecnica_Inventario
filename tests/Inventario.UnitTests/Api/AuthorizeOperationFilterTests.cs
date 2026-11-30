using Inventario.Api.Controllers;
using Inventario.Api.Documentation;
using Inventario.Api.Security;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;
namespace Inventario.UnitTests.Api
{
    public sealed class AuthorizeOperationFilterTests
    {
        [Theory]
        [InlineData(nameof(ProductsController.GetProducts), new[] { AccessScopes.Read })]
        [InlineData(nameof(ProductsController.CreateProduct), new[] { AccessScopes.Read, AccessScopes.Write })]
        public void RequiresTheScopesOfTheControllerAndTheAction(string action, string[] scopes)
        {
            var operation = new OpenApiOperation();
            new AuthorizeOperationFilter().Apply(operation, ContextFor(action));
            var requirement = Assert.Single(operation.Security!);
            Assert.Equal(scopes, Assert.Single(requirement.Values).Order());
            Assert.True(operation.Responses!.ContainsKey("401"));
            Assert.True(operation.Responses.ContainsKey("403"));
        }
        private static OperationFilterContext ContextFor(string action) =>
            new(
                new Microsoft.AspNetCore.Mvc.ApiExplorer.ApiDescription(),
                Substitute.For<ISchemaGenerator>(),
                new SchemaRepository(),
                new OpenApiDocument(),
                typeof(ProductsController).GetMethod(action)!);
    }
}
