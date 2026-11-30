using Inventario.Infrastructure.Configuration;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;
namespace Inventario.Infrastructure.Persistence
{
    public sealed class SqlConnectionFactory(IOptions<DatabaseOptions> options) : ISqlConnectionFactory
    {
        public SqlConnection CreateConnection() => new(options.Value.ConnectionString);
    }
}
