using System.Data;
using Dapper;
namespace Inventario.Infrastructure.Persistence
{
    public sealed record SqlStatement(string Sql, object? Parameters, CommandType Type = CommandType.Text)
    {
        public CommandDefinition ToCommand(CancellationToken cancellationToken) =>
            new(Sql, Parameters, commandType: Type, cancellationToken: cancellationToken);
    }
}
