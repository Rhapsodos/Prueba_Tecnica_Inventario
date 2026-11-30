using Inventario.Domain.Products;
namespace Inventario.UnitTests.Domain
{
    public static class ProductDetailsBuilder
    {
        public static ProductDetails Valid() => new(
            Sku: "JAR-001",
            Name: "Maceta de barro",
            Description: "Maceta de 20 cm",
            CategoryId: 1,
            UnitPrice: 59.90m,
            MinimumStock: 5,
            IsActive: true);
    }
}
