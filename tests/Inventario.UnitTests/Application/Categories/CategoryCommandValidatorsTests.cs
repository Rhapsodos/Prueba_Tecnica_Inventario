using Inventario.Application.Categories.Commands;
using Inventario.Domain.Categories;
namespace Inventario.UnitTests.Application.Categories
{
    public sealed class CategoryCommandValidatorsTests
    {
        private readonly CreateCategoryCommandValidator createValidator = new();
        private readonly UpdateCategoryCommandValidator updateValidator = new();
        [Fact]
        public void AcceptsAValidCategory() =>
            Assert.True(createValidator.Validate(new CreateCategoryCommand("Jardinería", "Exterior")).IsValid);
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void RequiresAName(string? name)
        {
            var result = createValidator.Validate(new CreateCategoryCommand(name!, null));
            Assert.Contains(result.Errors, error => error.PropertyName == "Name" && error.ErrorMessage == "El nombre es obligatorio.");
        }
        [Fact]
        public void LimitsTheNameAndDescriptionLength()
        {
            var command = new CreateCategoryCommand(
                new string('a', Category.NameMaxLength + 1),
                new string('a', Category.DescriptionMaxLength + 1));
            var properties = createValidator.Validate(command).Errors.Select(error => error.PropertyName);
            Assert.Equal(["Description", "Name"], properties.Order());
        }
        [Fact]
        public void UpdateRequiresAValidId() =>
            Assert.Contains(
                updateValidator.Validate(new UpdateCategoryCommand(0, "Jardinería", null, IsActive: true)).Errors,
                error => error.PropertyName == "Id");
    }
}
