using InventarioDb.Tests.Infrastructure;
using Microsoft.Data.SqlClient;

namespace InventarioDb.Tests.MovimientosStock;

/// <summary>
/// Simultaneous movements of the same product do not overwrite each other: the procedure locks
/// the product row. Uses its own product (created and removed as sa) because these calls commit.
/// </summary>
[Collection(SqlServerGroup.Name)]
public class ConcurrenciaTests(SqlServerFixture db)
{
    private const string Sku = "TST-CONCURRENCIA";
    private const int StockInicial = 10;
    private const int Salidas = 20;

    [Fact]
    public async Task ConcurrentExitsNeverOversellAndKardexSquares()
    {
        var productoId = await CrearProductoAsync();
        try
        {
            await using (var connection = new SqlConnection(db.AppConnectionString))
            {
                await connection.OpenAsync();
                await Movimientos.RegistrarAsync(connection, productoId, "ENTRADA", StockInicial);
            }

            // Every connection opens first; then all exits start at the same time.
            var abiertas = 0;
            var largada = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var resultados = await Task.WhenAll(Enumerable.Range(0, Salidas).Select(_ => Task.Run(async () =>
            {
                await using var connection = new SqlConnection(db.AppConnectionString);
                await connection.OpenAsync();
                if (Interlocked.Increment(ref abiertas) == Salidas)
                {
                    largada.SetResult();
                }

                await largada.Task;
                try
                {
                    await Movimientos.RegistrarAsync(connection, productoId, "SALIDA", 1);
                    return 0;
                }
                catch (SqlException ex)
                {
                    return ex.Number;
                }
            })));

            Assert.Equal(StockInicial, resultados.Count(r => r == 0));
            Assert.Equal(Salidas - StockInicial, resultados.Count(r => r == Movimientos.StockInsuficiente));

            Assert.Equal(0, await ScalarAsync<int>("SELECT StockActual FROM dbo.Productos WHERE Id = @id;", productoId));
            Assert.Equal(StockInicial + 1, await ScalarAsync<int>(
                "SELECT COUNT(*) FROM dbo.MovimientosInventario WHERE ProductoId = @id;", productoId));

            // Kárdex: cada StockAnterior es el StockResultante anterior y termina en el stock actual.
            Assert.Equal(0, await ScalarAsync<int>(
                """
                SELECT COUNT(*) FROM (
                    SELECT StockAnterior, LAG(StockResultante) OVER (ORDER BY Secuencia) AS Previo
                    FROM dbo.vw_Kardex WHERE ProductoId = @id) AS k
                WHERE k.Previo IS NOT NULL AND k.StockAnterior <> k.Previo;
                """,
                productoId));
            Assert.Equal(StockInicial, await ScalarAsync<int>(
                "SELECT COUNT(DISTINCT StockResultante) FROM dbo.vw_Kardex WHERE ProductoId = @id AND Tipo = N'SALIDA';",
                productoId));
        }
        finally
        {
            await BorrarProductoAsync(productoId);
        }
    }

    private async Task<int> CrearProductoAsync() =>
        await ScalarAsync<int>(
            """
            INSERT dbo.Productos (SKU, Nombre, CategoriaId, PrecioUnitario)
            SELECT @sku, N'Producto de prueba de concurrencia', MIN(Id), 1 FROM dbo.Categorias;
            SELECT CAST(SCOPE_IDENTITY() AS INT); -- Productos has a trigger: no OUTPUT without INTO

            """,
            null);

    private async Task BorrarProductoAsync(int productoId) =>
        await ScalarAsync<object>(
            """
            DELETE dbo.MovimientosInventario WHERE ProductoId = @id;
            DELETE dbo.Productos WHERE Id = @id;
            SELECT 0;
            """,
            productoId);

    /// <summary>Runs as sa in InventarioDB with <c>@id</c> and <c>@sku</c> parameters.</summary>
    private async Task<T> ScalarAsync<T>(string sql, int? productoId)
    {
        await using var connection = new SqlConnection(
            new SqlConnectionStringBuilder(db.ConnectionString) { InitialCatalog = "InventarioDB" }.ConnectionString);
        await connection.OpenAsync();
#pragma warning disable CA2100 // SQL comes from this class's own constants.
        await using var command = new SqlCommand(sql, connection);
#pragma warning restore CA2100
        command.Parameters.AddWithValue("@id", (object?)productoId ?? DBNull.Value);
        command.Parameters.AddWithValue("@sku", Sku);
        return (T)(await command.ExecuteScalarAsync())!;
    }
}
