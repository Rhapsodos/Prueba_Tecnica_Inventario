using Inventario.Domain.Products;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace Inventario.Infrastructure.ReadSide.Configurations
{
    public sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
    {
        public void Configure(EntityTypeBuilder<Product> builder)
        {
            ArgumentNullException.ThrowIfNull(builder);
            builder.ToTable("Productos");
            builder.HasKey(product => product.Id);
            builder.Ignore(product => product.IsBelowMinimumStock);
            builder.Property(product => product.Sku).HasColumnName("SKU");
            builder.Property(product => product.Name).HasColumnName("Nombre");
            builder.Property(product => product.Description).HasColumnName("Descripcion");
            builder.Property(product => product.CategoryId).HasColumnName("CategoriaId");
            builder.Property(product => product.UnitPrice).HasColumnName("PrecioUnitario").HasPrecision(18, 2);
            builder.Property(product => product.CurrentStock).HasColumnName("StockActual");
            builder.Property(product => product.MinimumStock).HasColumnName("StockMinimo");
            builder.Property(product => product.IsActive).HasColumnName("Activo");
            builder.Property(product => product.CreatedAt).HasColumnName("FechaCreacion");
            builder.Property(product => product.UpdatedAt).HasColumnName("FechaModificacion");
        }
    }
}
