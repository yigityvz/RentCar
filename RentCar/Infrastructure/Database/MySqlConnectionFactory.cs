using Microsoft.Extensions.Configuration;
using MySqlConnector;
using System.Threading.Tasks;

namespace RentCar.Web.Infrastructure.Database
{
    public class MySqlConnectionFactory : IDbConnectionFactory
    {
        private readonly string _cs;
        public MySqlConnectionFactory(IConfiguration cfg)
        {
            _cs = cfg.GetConnectionString("RentCar")
                  ?? throw new InvalidOperationException("ConnectionStrings:RentCar eksik.");
        }

        public async Task<MySqlConnection> CreateConnectionAsync()
        {
            var conn = new MySqlConnection(_cs);
            await conn.OpenAsync();
            return conn;
        }
    }
}
