using Inventario.Domain.Movements;
using Inventario.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace Inventario.Infrastructure.ReadSide.Configurations
{
    public sealed class InventoryMovementConfiguration : IEntityTypeConfiguration<InventoryMovement>
    {
        public void Configure(EntityTypeBuilder<InventoryMovement> builder)
        {
            ArgumentNullException.ThrowIfNull(builder);
            builder.ToTable("MovimientosInventario");
            builder.HasKey(movement => movement.Id);
            builder.Ignore(movement => movement.StockChange);
            builder.Property(movement => movement.ProductId).HasColumnName("ProductoId");
            builder.Property(movement => movement.Type).HasColumnName("Tipo")
                .HasConversion(type => MovementTypeCodes.ToDatabaseCode(type), code => MovementTypeCodes.FromDatabaseCode(code));
            builder.Property(movement => movement.Quantity).HasColumnName("Cantidad");
            builder.Property(movement => movement.PreviousStock).HasColumnName("StockAnterior");
            builder.Property(movement => movement.ResultingStock).HasColumnName("StockResultante");
            builder.Property(movement => movement.Reason).HasColumnName("Motivo");
            builder.Property(movement => movement.Reference).HasColumnName("Referencia");
            builder.Property(movement => movement.User).HasColumnName("Usuario");
            builder.Property(movement => movement.Date).HasColumnName("Fecha");
        }
    }
}
