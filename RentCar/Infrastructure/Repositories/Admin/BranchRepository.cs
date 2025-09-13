using Dapper;
using RentCar.Areas.Admin.Models;
using System.Data;
using RentCar.Web.Infrastructure.Database;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace RentCar.Infrastructure.Repositories.Admin
{
    public class BranchRepository : IBranchRepository
    {
        private readonly IDbConnectionFactory _factory;
        public BranchRepository(IDbConnectionFactory factory) => _factory = factory;

        public async Task<IEnumerable<BranchVm>> GetAllAsync()
        {
            using var conn = await _factory.CreateConnectionAsync();
            const string sql = @"SELECT Id, Name, City, Address, Phone, IsActive FROM Branches ORDER BY Name";
            return await conn.QueryAsync<BranchVm>(sql);
        }

        public async Task<BranchVm?> GetAsync(int id)
        {
            using var conn = await _factory.CreateConnectionAsync();
            const string sql = @"SELECT Id, Name, City, Address, Phone, IsActive FROM Branches WHERE Id=@id";
            return await conn.QueryFirstOrDefaultAsync<BranchVm>(sql, new { id });
        }

        public async Task<int> CreateAsync(BranchVm vm)
        {
            using var conn = await _factory.CreateConnectionAsync();
            const string sql = @"INSERT INTO Branches (Name, City, Address, Phone, IsActive, CreatedAt)
                                 VALUES (@Name, @City, @Address, @Phone, @IsActive, UTC_TIMESTAMP());
                                 SELECT LAST_INSERT_ID();";
            return await conn.ExecuteScalarAsync<int>(sql, vm);
        }

        public async Task UpdateAsync(BranchVm vm)
        {
            using var conn = await _factory.CreateConnectionAsync();
            const string sql = @"UPDATE Branches SET Name=@Name, City=@City, Address=@Address, Phone=@Phone, IsActive=@IsActive
                                 WHERE Id=@Id";
            await conn.ExecuteAsync(sql, vm);
        }

        public async Task DeleteAsync(int id)
        {
            using var conn = await _factory.CreateConnectionAsync();
            await conn.ExecuteAsync("DELETE FROM Branches WHERE Id=@id", new { id });
        }
    }
}
