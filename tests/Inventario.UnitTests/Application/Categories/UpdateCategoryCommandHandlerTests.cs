using Inventario.Application.Categories;
using Inventario.Application.Categories.Commands;
using Inventario.Application.Exceptions;
using Inventario.Domain.Categories;
namespace Inventario.UnitTests.Application.Categories
{
    public sealed class UpdateCategoryCommandHandlerTests
    {
        private readonly ICategoryWriteRepository repository = Substitute.For<ICategoryWriteRepository>();
        private readonly UpdateCategoryCommandHandler handler;
        public UpdateCategoryCommandHandlerTests() =>
            handler = new UpdateCategoryCommandHandler(repository, new CategoryRules(repository));
        [Fact]
        public async Task UpdatesAnExistingCategory()
        {
            repository.FindByIdAsync(3, Arg.Any<CancellationToken>()).Returns(TestData.ActiveCategory());
            await handler.HandleAsync(new UpdateCategoryCommand(3, "Jardín", "Exterior", IsActive: true), CancellationToken.None);
            await repository.Received(1).UpdateAsync(
                Arg.Is<Category>(category => category.Name == "Jardín" && category.Description == "Exterior"),
                Arg.Any<CancellationToken>());
        }
        [Fact]
        public async Task FailsWhenTheCategoryDoesNotExist() =>
            await Assert.ThrowsAsync<ResourceNotFoundException>(
                () => handler.HandleAsync(new UpdateCategoryCommand(99, "Jardín", null, IsActive: true), CancellationToken.None));
        [Fact]
        public async Task RejectsANameTakenByAnotherCategory()
        {
            repository.FindByIdAsync(3, Arg.Any<CancellationToken>()).Returns(TestData.ActiveCategory());
            repository.IsNameTakenAsync(Arg.Any<Category>(), Arg.Any<CancellationToken>()).Returns(true);
            await Assert.ThrowsAsync<ResourceConflictException>(
                () => handler.HandleAsync(new UpdateCategoryCommand(3, "Alimentos", null, IsActive: true), CancellationToken.None));
            await repository.DidNotReceive().UpdateAsync(Arg.Any<Category>(), Arg.Any<CancellationToken>());
        }
        [Fact]
        public async Task RejectsDeactivatingACategoryWithActiveProducts()
        {
            repository.FindByIdAsync(3, Arg.Any<CancellationToken>()).Returns(TestData.ActiveCategory());
            repository.HasActiveProductsAsync(Arg.Any<Category>(), Arg.Any<CancellationToken>()).Returns(true);
            await Assert.ThrowsAsync<ResourceConflictException>(
                () => handler.HandleAsync(new UpdateCategoryCommand(3, "Jardinería", null, IsActive: false), CancellationToken.None));
            await repository.DidNotReceive().UpdateAsync(Arg.Any<Category>(), Arg.Any<CancellationToken>());
        }
    }
}
