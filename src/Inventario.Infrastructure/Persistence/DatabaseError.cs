using Microsoft.Data.SqlClient;
namespace Inventario.Infrastructure.Persistence
{
    public sealed record DatabaseError(int Number, string Message)
    {
        public static DatabaseError From(SqlException exception)
        {
            ArgumentNullException.ThrowIfNull(exception);

            return new DatabaseError(exception.Number, exception.Message);
        }
    }
}
