using Inventario.Api.Errors;
using Inventario.Application.Exceptions;
using Inventario.Domain;
using Microsoft.AspNetCore.Mvc;
namespace Inventario.UnitTests.Api
{
    public sealed class ProblemDetailsMapperTests
    {
        [Theory]
        [MemberData(nameof(KnownErrors))]
        public void MapsEachErrorToItsStatusAndKeepsTheMessage(Exception exception, int status)
        {
            var problem = ProblemDetailsMapper.FromException(exception);
            Assert.Equal(status, problem.Status);
            Assert.Equal(exception.Message, problem.Detail);
        }
        [Fact]
        public void ValidationErrorsUseCamelCaseFieldNames()
        {
            var errors = new Dictionary<string, string[]> { ["UnitPrice"] = ["El precio unitario no puede ser negativo."] };
            var problem = Assert.IsType<ValidationProblemDetails>(ProblemDetailsMapper.FromException(new RequestValidationException(errors)));
            Assert.Equal(400, problem.Status);
            Assert.Equal("La solicitud no es válida.", problem.Title);
            Assert.Equal(["El precio unitario no puede ser negativo."], problem.Errors["unitPrice"]);
        }
        [Fact]
        public void AnUnexpectedErrorDoesNotLeakItsDetails()
        {
            var problem = ProblemDetailsMapper.FromException(new InvalidOperationException("Login failed for user 'sa'."));
            Assert.Equal(500, problem.Status);
            Assert.DoesNotContain("Login failed", problem.Detail, StringComparison.Ordinal);
        }
        [Theory]
        [InlineData("$.unitPrice", "unitPrice")]
        [InlineData("MinimumStock", "minimumStock")]
        [InlineData("Items.Name", "items.name")]
        public void ConvertsPropertyPathsToJsonFieldNames(string path, string expected) =>
            Assert.Equal(expected, ProblemDetailsMapper.ToFieldName(path));
        public static TheoryData<Exception, int> KnownErrors() => new()
        {
            { new ResourceNotFoundException("No existe el producto con Id 9."), 404 },
            { new ResourceConflictException("Ya existe un producto con el SKU 'A'."), 409 },
            { new BusinessRuleException("Stock insuficiente."), 422 },
            { new DomainRuleException("El campo nombre es obligatorio."), 422 },
        };
    }
}
