using Inventario.Application.Products;
using Inventario.Domain.Products;
using Inventario.Infrastructure.Persistence;
namespace Inventario.Infrastructure.WriteSide
{
    public sealed class ProductWriteRepository(SqlCommandRunner runner) : IProductWriteRepository
    {
        private const string SelectById = """
            SELECT Id, SKU AS Sku, Nombre AS Name, Descripcion AS Description, CategoriaId AS CategoryId,
                   PrecioUnitario AS UnitPrice, StockActual AS CurrentStock, StockMinimo AS MinimumStock,
                   Activo AS IsActive, FechaCreacion AS CreatedAt, FechaModificacion AS UpdatedAt
            FROM dbo.Productos
            WHERE Id = @Id;
            """;
        private const string SelectSkuTaken = """
            SELECT CAST(IIF(EXISTS (SELECT 1 FROM dbo.Productos WHERE SKU = @Sku AND Id <> @Id), 1, 0) AS BIT);
            """;
        private const string Insert = """
            INSERT dbo.Productos (SKU, Nombre, Descripcion, CategoriaId, PrecioUnitario, StockMinimo, Activo)
            VALUES (@Sku, @Name, @Description, @CategoryId, @UnitPrice, @MinimumStock, @IsActive);
            SELECT CAST(SCOPE_IDENTITY() AS INT);
            """;
        private const string Update = """
            UPDATE dbo.Productos
            SET SKU = @Sku, Nombre = @Name, Descripcion = @Description, CategoriaId = @CategoryId,
                PrecioUnitario = @UnitPrice, StockMinimo = @MinimumStock, Activo = @IsActive,
                FechaModificacion = SYSUTCDATETIME()
            WHERE Id = @Id;
            """;
        public Task<Product?> FindByIdAsync(int id, CancellationToken cancellationToken) =>
            runner.QuerySingleOrDefaultAsync<Product>(new SqlStatement(SelectById, new { Id = id }), cancellationToken);
        public async Task<bool> IsSkuTakenAsync(Product product, CancellationToken cancellationToken) =>
            await runner.ExecuteScalarAsync<bool>(new SqlStatement(SelectSkuTaken, product), cancellationToken);
        public async Task<int> AddAsync(Product product, CancellationToken cancellationToken) =>
            await runner.ExecuteScalarAsync<int>(new SqlStatement(Insert, product), cancellationToken);
        public Task UpdateAsync(Product product, CancellationToken cancellationToken) =>
            runner.ExecuteAsync(new SqlStatement(Update, product), cancellationToken);
    }
}
