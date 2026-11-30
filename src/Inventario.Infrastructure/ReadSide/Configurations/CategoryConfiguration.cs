using Inventario.Domain.Categories;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace Inventario.Infrastructure.ReadSide.Configurations
{
    public sealed class CategoryConfiguration : IEntityTypeConfiguration<Category>
    {
        public void Configure(EntityTypeBuilder<Category> builder)
        {
            ArgumentNullException.ThrowIfNull(builder);
            builder.ToTable("Categorias");
            builder.HasKey(category => category.Id);
            builder.Property(category => category.Name).HasColumnName("Nombre");
            builder.Property(category => category.Description).HasColumnName("Descripcion");
            builder.Property(category => category.IsActive).HasColumnName("Activo");
            builder.Property(category => category.CreatedAt).HasColumnName("FechaCreacion");
            builder.Property(category => category.UpdatedAt).HasColumnName("FechaModificacion");
        }
    }
}
