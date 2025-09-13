using MySqlConnector;
using System.Threading.Tasks;

namespace RentCar.Web.Infrastructure.Database
{
    public interface IDbConnectionFactory
    {
        Task<MySqlConnection> CreateConnectionAsync();
    }
}
