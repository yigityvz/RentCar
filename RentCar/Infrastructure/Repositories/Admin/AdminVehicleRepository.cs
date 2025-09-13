using Dapper;
using Microsoft.AspNetCore.Mvc.Rendering;
using RentCar.Areas.Admin.Models;
using RentCar.Web.Infrastructure.Database;
using System.Data;

namespace RentCar.Infrastructure.Repositories.Admin
{
    public class AdminVehicleRepository : IAdminVehicleRepository
    {
        private readonly IDbConnectionFactory _factory;
        public AdminVehicleRepository(IDbConnectionFactory factory) => _factory = factory;

        // === Vehicles (CRUD) ===

        public async Task<IEnumerable<VehicleListItemAdminVm>> GetListAsync()
        {
            const string sql = @"
SELECT v.Id, v.Plate, v.Brand, v.Model, v.DailyPrice, v.Status,
       b.City
FROM Vehicles v
JOIN Branches b ON b.Id = v.CurrentBranchId
ORDER BY v.Id DESC;";
            using var conn = await _factory.CreateConnectionAsync();
            return await conn.QueryAsync<VehicleListItemAdminVm>(sql);
        }

        public async Task<VehicleEditVm?> GetAsync(int id)
        {
            const string sql = @"
SELECT Id, CurrentBranchId, Plate, Brand, Model, Year, GearType, FuelType, Seats,
       DailyPrice, Status
FROM Vehicles
WHERE Id = @id;";
            using var conn = await _factory.CreateConnectionAsync();
            return await conn.QueryFirstOrDefaultAsync<VehicleEditVm>(sql, new { id });
        }

        public async Task<int> CreateAsync(VehicleEditVm vm)
        {
            const string sql = @"
INSERT INTO Vehicles
(CurrentBranchId, Plate, Brand, Model, Year, GearType, FuelType, Seats,
 DailyPrice, Status)
VALUES
(@CurrentBranchId, @Plate, @Brand, @Model, @Year, @GearType, @FuelType, @Seats,
 @DailyPrice, @Status);
SELECT LAST_INSERT_ID();";
            using var conn = await _factory.CreateConnectionAsync();
            var id = await conn.ExecuteScalarAsync<int>(sql, vm);
            return id;
        }

        public async Task UpdateAsync(VehicleEditVm vm)
        {
            const string sql = @"
UPDATE Vehicles SET
    CurrentBranchId = @CurrentBranchId,
    Plate           = @Plate,
    Brand           = @Brand,
    Model           = @Model,
    Year            = @Year,
    GearType        = @GearType,
    FuelType        = @FuelType,
    Seats           = @Seats,
    DailyPrice      = @DailyPrice,
    Status          = @Status
WHERE Id = @Id;";
            using var conn = await _factory.CreateConnectionAsync();
            await conn.ExecuteAsync(sql, vm);
        }

        public async Task DeleteAsync(int id)
        {
            const string sql = "DELETE FROM Vehicles WHERE Id = @id;";
            using var conn = await _factory.CreateConnectionAsync();
            await conn.ExecuteAsync(sql, new { id });
        }

        public async Task<IEnumerable<SelectListItem>> GetBranchesSelectListAsync()
        {
            const string sql = @"
SELECT Id, CONCAT(City, ' / ', Name) AS Text
FROM Branches
ORDER BY City, Name;";
            using var conn = await _factory.CreateConnectionAsync();
            var rows = await conn.QueryAsync<(int Id, string Text)>(sql);
            return rows.Select(r => new SelectListItem { Value = r.Id.ToString(), Text = r.Text });
        }

        // === Images ===

        public async Task AddImageAsync(int vehicleId, string pathOrUrl, bool isCover)
        {
            using var conn = await _factory.CreateConnectionAsync();
            
            // Eğer bu resim kapak olacaksa, diğerlerini kapak olmaktan çıkar
            if (isCover)
            {
                await conn.ExecuteAsync(
                    "UPDATE VehicleImages SET IsCover = 0 WHERE VehicleId = @vehicleId",
                    new { vehicleId });
            }

            // Önce mevcut maksimum SortOrder'ı al
            var maxSortOrder = await conn.ExecuteScalarAsync<int>(
                "SELECT COALESCE(MAX(SortOrder), 0) FROM VehicleImages WHERE VehicleId = @VehicleId",
                new { VehicleId = vehicleId });

            // Yeni resmi ekle
            const string insertSql = @"
INSERT INTO VehicleImages (VehicleId, PathOrUrl, IsCover, SortOrder)
VALUES (@VehicleId, @PathOrUrl, @IsCover, @SortOrder)";

            await conn.ExecuteAsync(insertSql, new
            {
                VehicleId = vehicleId,
                PathOrUrl = pathOrUrl,
                IsCover = isCover ? 1 : 0,
                SortOrder = maxSortOrder + 1
            });
        }

        public async Task<IEnumerable<VehicleImageAdminVm>> GetImagesAsync(int vehicleId)
        {
            using var conn = await _factory.CreateConnectionAsync();
            var sql = @"SELECT Id, PathOrUrl, IsCover, SortOrder 
                FROM VehicleImages 
                WHERE VehicleId=@vehicleId 
                ORDER BY IsCover DESC, SortOrder, Id";
            return await conn.QueryAsync<VehicleImageAdminVm>(sql, new { vehicleId });
        }

        public async Task MakeImageCoverAsync(int vehicleId, int imageId)
        {
            using var conn = await _factory.CreateConnectionAsync();
            
            // Önce tüm resimleri kapak olmaktan çıkar
            await conn.ExecuteAsync(
                "UPDATE VehicleImages SET IsCover = 0 WHERE VehicleId = @vehicleId",
                new { vehicleId });

            // Sonra seçilen resmi kapak yap
            await conn.ExecuteAsync(
                "UPDATE VehicleImages SET IsCover = 1 WHERE Id = @imageId",
                new { imageId });
        }

        // İki ayrı imza – ikisi de çalışsın
        public async Task DeleteImageAsync(int imageId)
        {
            using var conn = await _factory.CreateConnectionAsync();
            await conn.ExecuteAsync(
                "DELETE FROM VehicleImages WHERE Id=@imageId",
                new { imageId });
        }

        public async Task RemoveImageAsync(int imageId, int vehicleId)
        {
            using var conn = await _factory.CreateConnectionAsync();
            await conn.ExecuteAsync(
                "DELETE FROM VehicleImages WHERE Id=@imageId AND VehicleId=@vehicleId",
                new { imageId, vehicleId });
        }
    }
}
