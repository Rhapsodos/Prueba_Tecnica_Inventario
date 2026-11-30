using Inventario.Domain.Categories;
using Inventario.Domain.Products;
using Inventario.UnitTests.Domain;
namespace Inventario.UnitTests.Application
{
    public static class TestData
    {
        public static Category ActiveCategory(string name = "Jardinería") =>
            Category.Create(new CategoryDetails(name, null, IsActive: true));
        public static Category InactiveCategory() =>
            Category.Create(new CategoryDetails("Descontinuados", null, IsActive: false));
        public static Product ActiveProduct() => Product.Create(ProductDetailsBuilder.Valid());
        public static Product InactiveProduct() => Product.Create(ProductDetailsBuilder.Valid() with { IsActive = false });
    }
}
