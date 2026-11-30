using Inventario.Domain.Categories;
using Inventario.Domain.Movements;
using Inventario.Domain.Products;
using Inventario.Infrastructure.ReadSide.Configurations;
using Inventario.Infrastructure.ReadSide.Movements;
using Inventario.Infrastructure.ReadSide.Products;
using Microsoft.EntityFrameworkCore;
namespace Inventario.Infrastructure.ReadSide
{
    public sealed class InventoryReadDbContext(DbContextOptions<InventoryReadDbContext> options) : DbContext(options)
    {
        private const string ReadOnlyMessage = "The read model is read-only: write through the Dapper repositories.";
        public DbSet<Category> Categories => Set<Category>();
        public DbSet<Product> Products => Set<Product>();
        public DbSet<InventoryMovement> InventoryMovements => Set<InventoryMovement>();
        public IQueryable<ProductRow> ProductRows =>
            Products.Join(Categories, product => product.CategoryId, category => category.Id, (product, category) =>
                new ProductRow { Product = product, CategoryName = category.Name });
        public IQueryable<InventoryMovementRow> MovementRows =>
            InventoryMovements.Join(Products, movement => movement.ProductId, product => product.Id, (movement, product) =>
                new InventoryMovementRow { Movement = movement, ProductSku = product.Sku });
        public override int SaveChanges(bool acceptAllChangesOnSuccess) => throw new InvalidOperationException(ReadOnlyMessage);
        public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException(ReadOnlyMessage);
        protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
            configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
        protected override void OnModelCreating(ModelBuilder modelBuilder) =>
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(InventoryReadDbContext).Assembly);
    }
}
