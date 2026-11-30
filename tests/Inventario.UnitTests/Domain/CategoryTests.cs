using Inventario.Domain;
using Inventario.Domain.Categories;
namespace Inventario.UnitTests.Domain
{
    public sealed class CategoryTests
    {
        [Fact]
        public void CreateKeepsTheTrimmedDetails()
        {
            var category = Category.Create(new CategoryDetails("  Jardinería ", " Plantas y macetas ", IsActive: true));
            Assert.Equal("Jardinería", category.Name);
            Assert.Equal("Plantas y macetas", category.Description);
            Assert.True(category.IsActive);
        }
        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void CreateRejectsAnEmptyName(string name) =>
            Assert.Throws<DomainRuleException>(() => Category.Create(new CategoryDetails(name, null, IsActive: true)));
        [Fact]
        public void CreateRejectsATooLongName() =>
            Assert.Throws<DomainRuleException>(() => Category.Create(
                new CategoryDetails(new string('a', Category.NameMaxLength + 1), null, IsActive: true)));
        [Fact]
        public void CreateRejectsATooLongDescription() =>
            Assert.Throws<DomainRuleException>(() => Category.Create(
                new CategoryDetails("Jardinería", new string('a', Category.DescriptionMaxLength + 1), IsActive: true)));
        [Fact]
        public void CreateStoresABlankDescriptionAsMissing() =>
            Assert.Null(Category.Create(new CategoryDetails("Jardinería", "  ", IsActive: true)).Description);
        [Fact]
        public void UpdateReplacesTheDetails()
        {
            var category = Category.Create(new CategoryDetails("Jardinería", null, IsActive: true));
            category.Update(new CategoryDetails("Jardín", "Exterior", IsActive: false));
            Assert.Equal("Jardín", category.Name);
            Assert.Equal("Exterior", category.Description);
            Assert.False(category.IsActive);
        }
        [Fact]
        public void DeactivateMarksTheCategoryAsInactive()
        {
            var category = Category.Create(new CategoryDetails("Jardinería", null, IsActive: true));
            category.Deactivate();
            Assert.False(category.IsActive);
        }
    }
}
