using Inventario.Domain;
using Inventario.Domain.Products;
namespace Inventario.UnitTests.Domain
{
    public sealed class ProductTests
    {
        [Fact]
        public void CreateNormalizesTheSkuAndStartsWithoutStock()
        {
            var product = Product.Create(ProductDetailsBuilder.Valid() with { Sku = "  jar-001 ", Name = " Maceta " });
            Assert.Equal("JAR-001", product.Sku);
            Assert.Equal("Maceta", product.Name);
            Assert.Equal(0, product.CurrentStock);
            Assert.True(product.IsActive);
        }
        [Theory]
        [MemberData(nameof(InvalidDetails))]
        public void CreateRejectsInvalidDetails(ProductDetails details) =>
            Assert.Throws<DomainRuleException>(() => Product.Create(details));
        [Fact]
        public void UpdateReplacesTheDetails()
        {
            var product = Product.Create(ProductDetailsBuilder.Valid());
            product.Update(ProductDetailsBuilder.Valid() with { Name = "Maceta grande", UnitPrice = 99.90m, IsActive = false });
            Assert.Equal("Maceta grande", product.Name);
            Assert.Equal(99.90m, product.UnitPrice);
            Assert.False(product.IsActive);
        }
        [Fact]
        public void DeactivateMarksTheProductAsInactive()
        {
            var product = Product.Create(ProductDetailsBuilder.Valid());
            product.Deactivate();
            Assert.False(product.IsActive);
        }
        [Theory]
        [InlineData(0, false)]
        [InlineData(1, true)]
        public void IsBelowMinimumStockComparesTheCurrentStockWithTheMinimum(int minimumStock, bool expected) =>
            Assert.Equal(expected, Product.Create(ProductDetailsBuilder.Valid() with { MinimumStock = minimumStock }).IsBelowMinimumStock);
        public static TheoryData<ProductDetails> InvalidDetails() =>
        [
            ProductDetailsBuilder.Valid() with { Sku = " " },
            ProductDetailsBuilder.Valid() with { Sku = new string('A', Product.SkuMaxLength + 1) },
            ProductDetailsBuilder.Valid() with { Name = "" },
            ProductDetailsBuilder.Valid() with { Name = new string('a', Product.NameMaxLength + 1) },
            ProductDetailsBuilder.Valid() with { Description = new string('a', Product.DescriptionMaxLength + 1) },
            ProductDetailsBuilder.Valid() with { CategoryId = 0 },
            ProductDetailsBuilder.Valid() with { UnitPrice = -0.01m },
            ProductDetailsBuilder.Valid() with { UnitPrice = 1.005m },
            ProductDetailsBuilder.Valid() with { MinimumStock = -1 },
        ];
    }
}
