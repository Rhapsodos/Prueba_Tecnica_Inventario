using System.Data;
using Microsoft.Data.SqlClient;

namespace InventarioDb.Tests.MovimientosStock;

/// <summary>Calls <c>dbo.sp_RegistrarMovimiento</c> the way the API will (stored procedure + output parameters).</summary>
public static class Movimientos
{
    public const int StockInsuficiente = 52005;

    public static async Task<(long MovimientoId, int StockResultante)> RegistrarAsync(
        SqlConnection connection, int productoId, string tipo, int cantidad,
        SqlTransaction? transaction = null, string? usuario = null)
    {
        ArgumentNullException.ThrowIfNull(connection);
        await using var command = new SqlCommand("dbo.sp_RegistrarMovimiento", connection, transaction)
        {
            CommandType = CommandType.StoredProcedure,
        };
        command.Parameters.AddWithValue("@ProductoId", productoId);
        command.Parameters.AddWithValue("@Tipo", tipo);
        command.Parameters.AddWithValue("@Cantidad", cantidad);
        command.Parameters.AddWithValue("@Usuario", (object?)usuario ?? DBNull.Value);
        var id = command.Parameters.Add("@MovimientoId", SqlDbType.BigInt);
        id.Direction = ParameterDirection.Output;
        var stock = command.Parameters.Add("@StockResultante", SqlDbType.Int);
        stock.Direction = ParameterDirection.Output;

        await command.ExecuteNonQueryAsync();

        return ((long)id.Value, (int)stock.Value);
    }

#pragma warning disable CA2100 // SQL comes from the tests' own constants.
    public static async Task<T> ScalarAsync<T>(
        string connectionString, string sql, params (string Name, object Value)[] parameters)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        return (T)(await command.ExecuteScalarAsync())!;
    }
#pragma warning restore CA2100
}
