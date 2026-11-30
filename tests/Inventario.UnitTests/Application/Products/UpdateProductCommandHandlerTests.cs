using Inventario.Application.Exceptions;
using Inventario.Application.Products.Commands;
using Inventario.Domain.Products;
namespace Inventario.UnitTests.Application.Products
{
    public sealed class UpdateProductCommandHandlerTests
    {
        private readonly ProductCommandsFixture fixture = new();
        private readonly UpdateProductCommandHandler handler;
        public UpdateProductCommandHandlerTests()
        {
            handler = new UpdateProductCommandHandler(fixture.Products, fixture.Rules);
            fixture.Products.FindByIdAsync(10, Arg.Any<CancellationToken>()).Returns(TestData.ActiveProduct());
        }
        [Fact]
        public async Task UpdatesAnExistingProduct()
        {
            await handler.HandleAsync(ValidCommand() with { Name = "Maceta grande", UnitPrice = 79.00m }, CancellationToken.None);
            await fixture.Products.Received(1).UpdateAsync(
                Arg.Is<Product>(product => product.Name == "Maceta grande" && product.UnitPrice == 79.00m),
                Arg.Any<CancellationToken>());
        }
        [Fact]
        public async Task FailsWhenTheProductDoesNotExist() =>
            await Assert.ThrowsAsync<ResourceNotFoundException>(
                () => handler.HandleAsync(ValidCommand() with { Id = 99 }, CancellationToken.None));
        [Fact]
        public async Task RejectsASkuTakenByAnotherProduct()
        {
            fixture.Products.IsSkuTakenAsync(Arg.Any<Product>(), Arg.Any<CancellationToken>()).Returns(true);
            await Assert.ThrowsAsync<ResourceConflictException>(() => handler.HandleAsync(ValidCommand(), CancellationToken.None));
            await fixture.Products.DidNotReceive().UpdateAsync(Arg.Any<Product>(), Arg.Any<CancellationToken>());
        }
        [Fact]
        public async Task RejectsMovingAnActiveProductToAnInactiveCategory()
        {
            fixture.Categories.FindByIdAsync(2, Arg.Any<CancellationToken>()).Returns(TestData.InactiveCategory());
            await Assert.ThrowsAsync<BusinessRuleException>(
                () => handler.HandleAsync(ValidCommand() with { CategoryId = 2 }, CancellationToken.None));
        }
        [Fact]
        public async Task AllowsAnInactiveProductInAnInactiveCategory()
        {
            fixture.Categories.FindByIdAsync(2, Arg.Any<CancellationToken>()).Returns(TestData.InactiveCategory());
            await handler.HandleAsync(ValidCommand() with { CategoryId = 2, IsActive = false }, CancellationToken.None);
            await fixture.Products.Received(1).UpdateAsync(Arg.Any<Product>(), Arg.Any<CancellationToken>());
        }
        private static UpdateProductCommand ValidCommand() =>
            new(10, "JAR-001", "Maceta de barro", null, CategoryId: 1, UnitPrice: 59.90m, MinimumStock: 5, IsActive: true);
    }
}
