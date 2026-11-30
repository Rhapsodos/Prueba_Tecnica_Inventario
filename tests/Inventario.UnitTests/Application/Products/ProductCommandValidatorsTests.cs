using Inventario.Application.Products.Commands;
namespace Inventario.UnitTests.Application.Products
{
    public sealed class ProductCommandValidatorsTests
    {
        private readonly CreateProductCommandValidator createValidator = new();
        private readonly UpdateProductCommandValidator updateValidator = new();
        [Fact]
        public void AcceptsAValidProduct() =>
            Assert.True(createValidator.Validate(CreateProductCommandHandlerTests.ValidCommand()).IsValid);
        [Theory]
        [MemberData(nameof(InvalidCommands))]
        public void RejectsInvalidFields(CreateProductCommand command, string property) =>
            Assert.Contains(createValidator.Validate(command).Errors, error => error.PropertyName == property);
        [Fact]
        public void ExplainsTheErrorInSpanish()
        {
            var command = CreateProductCommandHandlerTests.ValidCommand() with { UnitPrice = -1 };
            var error = Assert.Single(createValidator.Validate(command).Errors);
            Assert.Equal("El precio unitario no puede ser negativo.", error.ErrorMessage);
        }
        [Fact]
        public void UpdateRequiresAValidId()
        {
            var command = new UpdateProductCommand(0, "JAR-001", "Maceta", null, 1, 10m, 0, IsActive: true);
            Assert.Contains(updateValidator.Validate(command).Errors, error => error.PropertyName == "Id");
        }
        public static TheoryData<CreateProductCommand, string> InvalidCommands()
        {
            var valid = CreateProductCommandHandlerTests.ValidCommand();

            return new TheoryData<CreateProductCommand, string>
            {
                { valid with { Sku = "" }, "Sku" },
                { valid with { Sku = new string('A', 51) }, "Sku" },
                { valid with { Name = " " }, "Name" },
                { valid with { Name = new string('a', 151) }, "Name" },
                { valid with { Description = new string('a', 1001) }, "Description" },
                { valid with { CategoryId = 0 }, "CategoryId" },
                { valid with { UnitPrice = -0.01m }, "UnitPrice" },
                { valid with { UnitPrice = 1.999m }, "UnitPrice" },
                { valid with { MinimumStock = -1 }, "MinimumStock" },
            };
        }
    }
}
