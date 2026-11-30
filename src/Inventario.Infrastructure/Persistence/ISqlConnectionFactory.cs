using Microsoft.Data.SqlClient;
namespace Inventario.Infrastructure.Persistence
{
    public interface ISqlConnectionFactory
    {
        SqlConnection CreateConnection();
    }
}
