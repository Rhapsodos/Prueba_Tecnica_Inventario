using Inventario.Application.Exceptions;
using Inventario.Application.Products.Commands;
using Inventario.Domain.Products;
namespace Inventario.UnitTests.Application.Products
{
    public sealed class CreateProductCommandHandlerTests
    {
        private readonly ProductCommandsFixture fixture = new();
        private readonly CreateProductCommandHandler handler;
        public CreateProductCommandHandlerTests() =>
            handler = new CreateProductCommandHandler(fixture.Products, fixture.Rules);
        [Fact]
        public async Task AddsTheProductAndReturnsItsId()
        {
            fixture.Products.AddAsync(Arg.Any<Product>(), Arg.Any<CancellationToken>()).Returns(42);
            var id = await handler.HandleAsync(ValidCommand() with { Sku = "jar-001" }, CancellationToken.None);
            Assert.Equal(42, id);
            await fixture.Products.Received(1).AddAsync(
                Arg.Is<Product>(product => product.Sku == "JAR-001" && product.IsActive && product.CurrentStock == 0),
                Arg.Any<CancellationToken>());
        }
        [Fact]
        public async Task RejectsACategoryThatDoesNotExist() =>
            await Assert.ThrowsAsync<BusinessRuleException>(
                () => handler.HandleAsync(ValidCommand() with { CategoryId = 99 }, CancellationToken.None));
        [Fact]
        public async Task RejectsAnInactiveCategory()
        {
            fixture.Categories.FindByIdAsync(2, Arg.Any<CancellationToken>()).Returns(TestData.InactiveCategory());
            await Assert.ThrowsAsync<BusinessRuleException>(
                () => handler.HandleAsync(ValidCommand() with { CategoryId = 2 }, CancellationToken.None));
        }
        [Fact]
        public async Task RejectsASkuThatIsAlreadyTaken()
        {
            fixture.Products.IsSkuTakenAsync(Arg.Any<Product>(), Arg.Any<CancellationToken>()).Returns(true);
            await Assert.ThrowsAsync<ResourceConflictException>(() => handler.HandleAsync(ValidCommand(), CancellationToken.None));
            await fixture.Products.DidNotReceive().AddAsync(Arg.Any<Product>(), Arg.Any<CancellationToken>());
        }
        public static CreateProductCommand ValidCommand() =>
            new("JAR-001", "Maceta de barro", "Maceta de 20 cm", CategoryId: 1, UnitPrice: 59.90m, MinimumStock: 5);
    }
}
