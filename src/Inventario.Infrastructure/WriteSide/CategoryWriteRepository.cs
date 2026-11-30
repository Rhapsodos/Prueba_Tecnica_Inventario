using Inventario.Application.Categories;
using Inventario.Domain.Categories;
using Inventario.Infrastructure.Persistence;
namespace Inventario.Infrastructure.WriteSide
{
    public sealed class CategoryWriteRepository(SqlCommandRunner runner) : ICategoryWriteRepository
    {
        private const string SelectById = """
            SELECT Id, Nombre AS Name, Descripcion AS Description, Activo AS IsActive,
                   FechaCreacion AS CreatedAt, FechaModificacion AS UpdatedAt
            FROM dbo.Categorias
            WHERE Id = @Id;
            """;
        private const string SelectNameTaken = """
            SELECT CAST(IIF(EXISTS (SELECT 1 FROM dbo.Categorias WHERE Nombre = @Name AND Id <> @Id), 1, 0) AS BIT);
            """;
        private const string SelectHasActiveProducts = """
            SELECT CAST(IIF(EXISTS (SELECT 1 FROM dbo.Productos WHERE CategoriaId = @Id AND Activo = 1), 1, 0) AS BIT);
            """;
        private const string Insert = """
            INSERT dbo.Categorias (Nombre, Descripcion, Activo) VALUES (@Name, @Description, @IsActive);
            SELECT CAST(SCOPE_IDENTITY() AS INT);
            """;
        private const string Update = """
            UPDATE dbo.Categorias
            SET Nombre = @Name, Descripcion = @Description, Activo = @IsActive, FechaModificacion = SYSUTCDATETIME()
            WHERE Id = @Id;
            """;
        public Task<Category?> FindByIdAsync(int id, CancellationToken cancellationToken) =>
            runner.QuerySingleOrDefaultAsync<Category>(new SqlStatement(SelectById, new { Id = id }), cancellationToken);
        public async Task<bool> IsNameTakenAsync(Category category, CancellationToken cancellationToken) =>
            await runner.ExecuteScalarAsync<bool>(new SqlStatement(SelectNameTaken, category), cancellationToken);
        public async Task<bool> HasActiveProductsAsync(Category category, CancellationToken cancellationToken) =>
            await runner.ExecuteScalarAsync<bool>(new SqlStatement(SelectHasActiveProducts, category), cancellationToken);
        public async Task<int> AddAsync(Category category, CancellationToken cancellationToken) =>
            await runner.ExecuteScalarAsync<int>(new SqlStatement(Insert, category), cancellationToken);
        public Task UpdateAsync(Category category, CancellationToken cancellationToken) =>
            runner.ExecuteAsync(new SqlStatement(Update, category), cancellationToken);
    }
}
