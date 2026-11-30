using Inventario.Application.Categories;
using Inventario.Application.Categories.Commands;
using Inventario.Application.Exceptions;
using Inventario.Domain.Categories;
namespace Inventario.UnitTests.Application.Categories
{
    public sealed class CreateCategoryCommandHandlerTests
    {
        private readonly ICategoryWriteRepository repository = Substitute.For<ICategoryWriteRepository>();
        private readonly CreateCategoryCommandHandler handler;
        public CreateCategoryCommandHandlerTests() =>
            handler = new CreateCategoryCommandHandler(repository, new CategoryRules(repository));
        [Fact]
        public async Task AddsAnActiveCategoryAndReturnsItsId()
        {
            repository.AddAsync(Arg.Any<Category>(), Arg.Any<CancellationToken>()).Returns(7);
            var id = await handler.HandleAsync(new CreateCategoryCommand(" Jardinería ", "Exterior"), CancellationToken.None);
            Assert.Equal(7, id);
            await repository.Received(1).AddAsync(
                Arg.Is<Category>(category => category.Name == "Jardinería" && category.IsActive),
                Arg.Any<CancellationToken>());
        }
        [Fact]
        public async Task RejectsANameThatIsAlreadyTaken()
        {
            repository.IsNameTakenAsync(Arg.Any<Category>(), Arg.Any<CancellationToken>()).Returns(true);
            await Assert.ThrowsAsync<ResourceConflictException>(
                () => handler.HandleAsync(new CreateCategoryCommand("Jardinería", null), CancellationToken.None));
            await repository.DidNotReceive().AddAsync(Arg.Any<Category>(), Arg.Any<CancellationToken>());
        }
    }
}
