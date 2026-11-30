using Inventario.Application.Categories;
using Inventario.Application.Products;
namespace Inventario.UnitTests.Application.Products
{
    public sealed class ProductCommandsFixture
    {
        public ProductCommandsFixture()
        {
            Rules = new ProductRules(Products, Categories);
            Categories.FindByIdAsync(1, Arg.Any<CancellationToken>()).Returns(TestData.ActiveCategory());
        }
        public IProductWriteRepository Products { get; } = Substitute.For<IProductWriteRepository>();
        public ICategoryWriteRepository Categories { get; } = Substitute.For<ICategoryWriteRepository>();
        public ProductRules Rules { get; }
    }
}
