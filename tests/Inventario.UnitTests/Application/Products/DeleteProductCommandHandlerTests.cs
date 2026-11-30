using Inventario.Application.Exceptions;
using Inventario.Application.Products.Commands;
using Inventario.Domain.Products;
namespace Inventario.UnitTests.Application.Products
{
    public sealed class DeleteProductCommandHandlerTests
    {
        private readonly ProductCommandsFixture fixture = new();
        private readonly DeleteProductCommandHandler handler;
        public DeleteProductCommandHandlerTests() =>
            handler = new DeleteProductCommandHandler(fixture.Products, fixture.Rules);
        [Fact]
        public async Task DeactivatesTheProductInsteadOfDeletingIt()
        {
            fixture.Products.FindByIdAsync(10, Arg.Any<CancellationToken>()).Returns(TestData.ActiveProduct());
            await handler.HandleAsync(new DeleteProductCommand(10), CancellationToken.None);
            await fixture.Products.Received(1).UpdateAsync(Arg.Is<Product>(product => !product.IsActive), Arg.Any<CancellationToken>());
        }
        [Fact]
        public async Task DoesNothingWhenTheProductIsAlreadyInactive()
        {
            fixture.Products.FindByIdAsync(10, Arg.Any<CancellationToken>()).Returns(TestData.InactiveProduct());
            await handler.HandleAsync(new DeleteProductCommand(10), CancellationToken.None);
            await fixture.Products.DidNotReceive().UpdateAsync(Arg.Any<Product>(), Arg.Any<CancellationToken>());
        }
        [Fact]
        public async Task FailsWhenTheProductDoesNotExist() =>
            await Assert.ThrowsAsync<ResourceNotFoundException>(
                () => handler.HandleAsync(new DeleteProductCommand(99), CancellationToken.None));
    }
}
