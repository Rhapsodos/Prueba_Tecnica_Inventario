using Dapper;
using Microsoft.Data.SqlClient;
namespace Inventario.Infrastructure.Persistence
{
    public sealed class SqlCommandRunner(ISqlConnectionFactory connectionFactory)
    {
        public Task<T?> QuerySingleOrDefaultAsync<T>(SqlStatement statement, CancellationToken cancellationToken) =>
            RunAsync(connection => connection.QuerySingleOrDefaultAsync<T>(Command(statement, cancellationToken)));
        public Task<T?> ExecuteScalarAsync<T>(SqlStatement statement, CancellationToken cancellationToken) =>
            RunAsync(connection => connection.ExecuteScalarAsync<T>(Command(statement, cancellationToken)));
        public Task<int> ExecuteAsync(SqlStatement statement, CancellationToken cancellationToken) =>
            RunAsync(connection => connection.ExecuteAsync(Command(statement, cancellationToken)));
        private static CommandDefinition Command(SqlStatement statement, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(statement);

            return statement.ToCommand(cancellationToken);
        }
        private async Task<T> RunAsync<T>(Func<SqlConnection, Task<T>> operation)
        {
            try
            {
                await using var connection = connectionFactory.CreateConnection();

                return await operation(connection);
            }
            catch (SqlException exception) when (DatabaseErrorTranslator.CanTranslate(DatabaseError.From(exception)))
            {
                throw DatabaseErrorTranslator.Translate(DatabaseError.From(exception), exception);
            }
        }
    }
}
