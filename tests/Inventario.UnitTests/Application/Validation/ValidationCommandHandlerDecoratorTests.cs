using FluentValidation;
using Inventario.Application.Abstractions;
using Inventario.Application.Categories.Commands;
using Inventario.Application.Exceptions;
using Inventario.Application.Validation;
namespace Inventario.UnitTests.Application.Validation
{
    public sealed class ValidationCommandHandlerDecoratorTests
    {
        private readonly ICommandHandler<CreateCategoryCommand, int> inner = Substitute.For<ICommandHandler<CreateCategoryCommand, int>>();
        private readonly ValidationCommandHandlerDecorator<CreateCategoryCommand, int> decorator;
        public ValidationCommandHandlerDecoratorTests() =>
            decorator = new ValidationCommandHandlerDecorator<CreateCategoryCommand, int>(
                inner,
                new IValidator<CreateCategoryCommand>[] { new CreateCategoryCommandValidator() });
        [Fact]
        public async Task CallsTheHandlerWhenTheCommandIsValid()
        {
            var command = new CreateCategoryCommand("Jardinería", null);
            inner.HandleAsync(command, Arg.Any<CancellationToken>()).Returns(3);
            Assert.Equal(3, await decorator.HandleAsync(command, CancellationToken.None));
        }
        [Fact]
        public async Task RejectsAnInvalidCommandWithItsErrorsGroupedByField()
        {
            var command = new CreateCategoryCommand("", new string('a', 501));
            var exception = await Assert.ThrowsAsync<RequestValidationException>(
                () => decorator.HandleAsync(command, CancellationToken.None));
            Assert.Equal(["Description", "Name"], exception.Errors.Keys.Order());
            await inner.DidNotReceive().HandleAsync(Arg.Any<CreateCategoryCommand>(), Arg.Any<CancellationToken>());
        }
    }
}
