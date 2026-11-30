using System.Data;
using Dapper;
using Inventario.Application.Movements;
using Inventario.Application.Movements.Commands;
using Inventario.Infrastructure.Persistence;
namespace Inventario.Infrastructure.WriteSide
{
    public sealed class InventoryMovementWriteRepository(SqlCommandRunner runner) : IInventoryMovementWriteRepository
    {
        private const string RegisterProcedure = "dbo.sp_RegistrarMovimiento";
        private const string MovementIdParameter = "@MovimientoId";
        public async Task<long> RegisterAsync(RegisterInventoryMovementCommand command, CancellationToken cancellationToken)
        {
            var parameters = ProcedureParameters(command);
            await runner.ExecuteAsync(new SqlStatement(RegisterProcedure, parameters, CommandType.StoredProcedure), cancellationToken);

            return parameters.Get<long>(MovementIdParameter);
        }
        private static DynamicParameters ProcedureParameters(RegisterInventoryMovementCommand command)
        {
            ArgumentNullException.ThrowIfNull(command);
            var parameters = new DynamicParameters();
            parameters.Add("@ProductoId", command.ProductId, DbType.Int32);
            parameters.Add("@Tipo", MovementTypeCodes.ToDatabaseCode(command.Type), DbType.String);
            parameters.Add("@Cantidad", command.Quantity, DbType.Int32);
            parameters.Add("@Motivo", command.Reason, DbType.String);
            parameters.Add("@Referencia", command.Reference, DbType.String);
            parameters.Add("@Usuario", command.User, DbType.String);
            parameters.Add(MovementIdParameter, dbType: DbType.Int64, direction: ParameterDirection.Output);

            return parameters;
        }
    }
}
