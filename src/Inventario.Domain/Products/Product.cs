namespace Inventario.Domain.Products
{
    public sealed class Product
    {
        public const int SkuMaxLength = 50;
        public const int NameMaxLength = 150;
        public const int DescriptionMaxLength = 1000;
        private Product()
        {
            Sku = string.Empty;
            Name = string.Empty;
        }
        public int Id { get; private set; }
        public string Sku { get; private set; }
        public string Name { get; private set; }
        public string? Description { get; private set; }
        public int CategoryId { get; private set; }
        public decimal UnitPrice { get; private set; }
        public int CurrentStock { get; private set; }
        public int MinimumStock { get; private set; }
        public bool IsActive { get; private set; }
        public DateTime CreatedAt { get; private set; }
        public DateTime? UpdatedAt { get; private set; }
        public bool IsBelowMinimumStock => CurrentStock < MinimumStock;
        public static Product Create(ProductDetails details)
        {
            var product = new Product();
            product.Update(details);

            return product;
        }
        public void Update(ProductDetails details)
        {
            ArgumentNullException.ThrowIfNull(details);
            Sku = Guard.RequiredText(details.Sku, SkuMaxLength, "SKU").ToUpperInvariant();
            Name = Guard.RequiredText(details.Name, NameMaxLength, "nombre");
            Description = Guard.OptionalText(details.Description, DescriptionMaxLength, "descripción");
            CategoryId = Guard.Positive(details.CategoryId, "categoría");
            UnitPrice = Guard.Money(details.UnitPrice, "precio unitario");
            MinimumStock = Guard.NotNegative(details.MinimumStock, "stock mínimo");
            IsActive = details.IsActive;
        }
        public void Deactivate() => IsActive = false;
    }
}
