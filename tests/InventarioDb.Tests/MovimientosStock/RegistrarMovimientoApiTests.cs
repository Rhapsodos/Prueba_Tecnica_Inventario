using InventarioDb.Tests.Infrastructure;
using Microsoft.Data.SqlClient;

namespace InventarioDb.Tests.MovimientosStock;

/// <summary>
/// The API user registers movements through the procedure and reads the views, but cannot write
/// MovimientosInventario directly. A failing exit changes nothing.
/// </summary>
[Collection(SqlServerGroup.Name)]
public class RegistrarMovimientoApiTests(SqlServerFixture db)
{
    private const string Sku = "ELE-003";

    [Fact]
    public async Task ApiUserRegistersMovementsThroughTheProcedure()
    {
        var productoId = await ProductoIdAsync();
        var antes = await StockAsync(productoId);

        await using var connection = new SqlConnection(db.AppConnectionString);
        await connection.OpenAsync();
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync();

        var entrada = await Movimientos.RegistrarAsync(connection, productoId, "ENTRADA", 5, transaction, "api-prueba");
        var salida = await Movimientos.RegistrarAsync(connection, productoId, "SALIDA", 2, transaction);
        var ajuste = await Movimientos.RegistrarAsync(connection, productoId, "AJUSTE", -1, transaction);

        Assert.Equal(antes + 5, entrada.StockResultante);
        Assert.Equal(antes + 3, salida.StockResultante);
        Assert.Equal(antes + 2, ajuste.StockResultante);
        Assert.True(salida.MovimientoId > entrada.MovimientoId);

        await using (var vista = new SqlCommand(
            "SELECT StockActual FROM dbo.vw_StockActual WHERE ProductoId = @id;", connection, transaction))
        {
            vista.Parameters.AddWithValue("@id", productoId);
            Assert.Equal(antes + 2, (int)(await vista.ExecuteScalarAsync())!);
        }

        await using (var kardex = new SqlCommand(
            "SELECT TOP (1) StockResultante FROM dbo.vw_Kardex WHERE ProductoId = @id ORDER BY Secuencia DESC;",
            connection, transaction))
        {
            kardex.Parameters.AddWithValue("@id", productoId);
            Assert.Equal(antes + 2, (int)(await kardex.ExecuteScalarAsync())!);
        }

        await transaction.RollbackAsync();
        Assert.Equal(antes, await StockAsync(productoId));
    }

    [Theory]
    [InlineData("INSERT dbo.MovimientosInventario (ProductoId, Tipo, Cantidad, StockAnterior, StockResultante) SELECT TOP (1) Id, N'ENTRADA', 1, StockActual, StockActual + 1 FROM dbo.Productos;")]
    [InlineData("UPDATE dbo.MovimientosInventario SET Motivo = N'x';")]
    [InlineData("DELETE FROM dbo.MovimientosInventario;")]
    public async Task ApiUserCannotWriteMovementsDirectly(string sql)
    {
        var antes = await Movimientos.ScalarAsync<int>(
            db.ConnectionString, "SELECT COUNT(*) FROM InventarioDB.dbo.MovimientosInventario;");

        var ex = await Assert.ThrowsAsync<SqlException>(() => Movimientos.ScalarAsync<object>(db.AppConnectionString, sql));

        Assert.Equal(229, ex.Number);
        Assert.Equal(antes, await Movimientos.ScalarAsync<int>(
            db.ConnectionString, "SELECT COUNT(*) FROM InventarioDB.dbo.MovimientosInventario;"));
    }

    [Fact]
    public async Task ExitLargerThanStockFailsWithoutChanges()
    {
        var productoId = await ProductoIdAsync();
        var stock = await StockAsync(productoId);
        var movimientos = await Movimientos.ScalarAsync<int>(
            db.ConnectionString, "SELECT COUNT(*) FROM InventarioDB.dbo.MovimientosInventario;");

        await using var connection = new SqlConnection(db.AppConnectionString);
        await connection.OpenAsync();
        var ex = await Assert.ThrowsAsync<SqlException>(
            () => Movimientos.RegistrarAsync(connection, productoId, "SALIDA", stock + 1));

        Assert.Equal(Movimientos.StockInsuficiente, ex.Number);
        Assert.StartsWith("Stock insuficiente", ex.Message, StringComparison.Ordinal);
        Assert.Equal(stock, await StockAsync(productoId));
        Assert.Equal(movimientos, await Movimientos.ScalarAsync<int>(
            db.ConnectionString, "SELECT COUNT(*) FROM InventarioDB.dbo.MovimientosInventario;"));
    }

    private Task<int> ProductoIdAsync() =>
        Movimientos.ScalarAsync<int>(
            db.ConnectionString, "SELECT Id FROM InventarioDB.dbo.Productos WHERE SKU = @sku;", ("@sku", Sku));

    private Task<int> StockAsync(int productoId) =>
        Movimientos.ScalarAsync<int>(
            db.ConnectionString, "SELECT StockActual FROM InventarioDB.dbo.Productos WHERE Id = @id;", ("@id", productoId));
}
