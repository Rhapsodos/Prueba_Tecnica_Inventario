namespace Inventario.Domain.Categories
{
    public sealed class Category
    {
        public const int NameMaxLength = 100;
        public const int DescriptionMaxLength = 500;
        private Category()
        {
            Name = string.Empty;
        }
        public int Id { get; private set; }
        public string Name { get; private set; }
        public string? Description { get; private set; }
        public bool IsActive { get; private set; }
        public DateTime CreatedAt { get; private set; }
        public DateTime? UpdatedAt { get; private set; }
        public static Category Create(CategoryDetails details)
        {
            var category = new Category();
            category.Update(details);

            return category;
        }
        public void Update(CategoryDetails details)
        {
            ArgumentNullException.ThrowIfNull(details);
            Name = Guard.RequiredText(details.Name, NameMaxLength, "nombre");
            Description = Guard.OptionalText(details.Description, DescriptionMaxLength, "descripción");
            IsActive = details.IsActive;
        }
        public void Deactivate() => IsActive = false;
    }
}
