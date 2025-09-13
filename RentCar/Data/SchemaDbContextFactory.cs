using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace RentCar.Web.Data
{
    public class SchemaDbContextFactory : IDesignTimeDbContextFactory<SchemaDbContext>
    {
        public SchemaDbContext CreateDbContext(string[] args)
        {
            string cs;

            try
            {
                var config = new ConfigurationBuilder()
                    .SetBasePath(Directory.GetCurrentDirectory())
                    .AddJsonFile("appsettings.json", optional: true, reloadOnChange: false)
                    .AddJsonFile("appsettings.Development.json", optional: true, reloadOnChange: false)
                    .AddEnvironmentVariables()
                    .Build();

                cs = config.GetConnectionString("RentCar")
                     ?? throw new InvalidOperationException("ConnectionStrings:RentCar bulunamadı.");
            }
            catch
            {
                // JSON dosyası yok/bozuksa buraya düşer
                cs = "Server=localhost;Port=3306;Database=rentcar;User Id=root;Password=12345678;TreatTinyAsBoolean=true";
            }

            var options = new DbContextOptionsBuilder<SchemaDbContext>()
                // AutoDetect sorun çıkarırsa sabitleyebilirsin:
                // .UseMySql(cs, new MySqlServerVersion(new Version(8, 0, 36)))
                .UseMySql(cs, ServerVersion.AutoDetect(cs))
                .Options;

            return new SchemaDbContext(options);
        }
    }
}
