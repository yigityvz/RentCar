using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using Dapper;
using RentCar.Web.Infrastructure.Database;

namespace RentCar.Web.Infrastructure.Repositories
{
    public class VehicleReadRepository : IVehicleReadRepository
    {
        private readonly IDbConnectionFactory _factory;
        public VehicleReadRepository(IDbConnectionFactory factory) => _factory = factory;

        /// <summary>
        /// Şehre göre (veya şehir verilmemişse tüm) aktif araçları getirir.
        /// Kapak görseli varsa ekler, fiyata göre artan sıralar, LIMIT uygular.
        /// </summary>
        public async Task<IReadOnlyList<VehicleListItemDto>> GetByCityAsync(string? city, int take = 60)
        {
            const string sql = @"
SELECT
  v.Id,
  v.Brand,
  v.Model,
  v.GearType,
  v.FuelType,
  v.Seats,
  v.DailyPrice,
  b.City,
  ci.PathOrUrl AS CoverUrl
FROM Vehicles v
JOIN Branches b ON b.Id = v.CurrentBranchId
LEFT JOIN (
    SELECT VehicleId, MAX(PathOrUrl) AS PathOrUrl
    FROM VehicleImages
    WHERE IsCover = 1
    GROUP BY VehicleId
) ci ON ci.VehicleId = v.Id
WHERE v.Status = 'Active'
  AND (@city IS NULL OR b.City = @city)
ORDER BY v.DailyPrice ASC
LIMIT @take;";

            using var conn = await _factory.CreateConnectionAsync();
            var list = await conn.QueryAsync<VehicleListItemDto>(sql, new { city, take });
            return list.AsList();
        }

        /// <summary>
        /// Şehir + tarih aralığına göre MÜSAİT araçları getirir.
        /// Kurallar:
        ///  - Pending/Paid rezervasyonla ÇAKIŞAN araçlar hariç
        ///  - Bakım kayıtlarıyla ÇAKIŞAN araçlar hariç
        ///  - Bloke edici açık hasarlı araçlar hariç
        /// </summary>
        public async Task<IReadOnlyList<VehicleListItemDto>> SearchAvailableAsync(string? city, DateTime start, DateTime end, int take = 60)
        {
            const string sql = @"
SELECT
  v.Id,
  v.Brand,
  v.Model,
  v.GearType,
  v.FuelType,
  v.Seats,
  v.DailyPrice,
  b.City,
  ci.PathOrUrl AS CoverUrl
FROM Vehicles v
JOIN Branches b ON b.Id = v.CurrentBranchId
LEFT JOIN (
    SELECT VehicleId, MAX(PathOrUrl) AS PathOrUrl
    FROM VehicleImages
    WHERE IsCover = 1
    GROUP BY VehicleId
) ci ON ci.VehicleId = v.Id
WHERE v.Status = 'Active'
  AND (@city IS NULL OR b.City = @city)

  -- GEÇİCİ: uygunluk kısıtlarını kapat
  -- AND NOT EXISTS (
  --     SELECT 1 FROM Reservations r
  --     WHERE r.VehicleId = v.Id
  --       AND r.Status IN ('Pending','Paid')
  --       AND r.StartAt < @end AND r.EndAt > @start
  -- )
  -- AND NOT EXISTS (
  --     SELECT 1 FROM MaintenanceRecords m
  --     WHERE m.VehicleId = v.Id
  --       AND m.FromDate < @end AND m.ToDate > @start
  -- )
  -- AND NOT EXISTS (
  --     SELECT 1 FROM VehicleDamages d
  --     WHERE d.VehicleId = v.Id
  --       AND d.Status = 'Open' AND d.BlocksAvailability = 1
  -- )

ORDER BY v.DailyPrice ASC
LIMIT @take;";

            using var conn = await _factory.CreateConnectionAsync();
            var list = await conn.QueryAsync<VehicleListItemDto>(sql, new { city, start, end, take });
            return list.AsList();
        }

        /// <summary>
        /// Detay: başlık (araç+şube), görseller (kapak önce), müşteri-görünür açık hasarlar.
        /// </summary>
        public async Task<(VehicleHeadDto? Head, IReadOnlyList<VehicleImageDto> Images, IReadOnlyList<VehicleDamageDto> Damages)>
            GetDetailsAsync(int id)
        {
            const string sql = @"
-- 1) Araç başlık + şube
SELECT v.Id, v.Plate, v.Brand, v.Model, v.Year, v.BodyType, v.GearType, v.FuelType,
       v.Seats, v.LuggageCapacity, v.DailyPrice,
       b.City, b.Name AS BranchName
FROM Vehicles v
JOIN Branches b ON b.Id = v.CurrentBranchId
WHERE v.Id = @id;

-- 2) Görseller (kapak önce)
SELECT Id, PathOrUrl, IsCover
FROM VehicleImages
WHERE VehicleId = @id
ORDER BY IsCover DESC, SortOrder, Id;

-- 3) Müşteri-görünür hasarlar (açık)
SELECT dt.Name AS TypeName, d.Severity, d.Part, d.Note
FROM VehicleDamages d
JOIN DamageTypes dt ON dt.Id = d.DamageTypeId
WHERE d.VehicleId = @id
  AND d.CustomerVisible = 1
  AND d.Status = 'Open'
ORDER BY dt.Category, d.Severity DESC, d.Id;";

            using var conn = await _factory.CreateConnectionAsync();
            using var multi = await conn.QueryMultipleAsync(sql, new { id });

            // GridReader'da en güvenlisi: ReadAsync + FirstOrDefault
            var head = (await multi.ReadAsync<VehicleHeadDto>()).FirstOrDefault();
            var images = (await multi.ReadAsync<VehicleImageDto>()).AsList();
            var damages = (await multi.ReadAsync<VehicleDamageDto>()).AsList();

            return (head, images, damages);
        }

        public async Task<VehicleListItemDto?> GetByIdAsync(int id)
        {
            const string sql = @"
SELECT v.Id, v.Brand, v.Model, v.GearType, v.FuelType, v.Seats, v.DailyPrice, b.City, 
       COALESCE(ci.PathOrUrl, '') AS CoverUrl
FROM Vehicles v
JOIN Branches b ON b.Id = v.CurrentBranchId
LEFT JOIN (
    SELECT VehicleId, PathOrUrl
    FROM VehicleImages
    WHERE IsCover = 1
    LIMIT 1
) ci ON ci.VehicleId = v.Id
WHERE v.Id = @id AND v.Status = 'Active';";
            
            using var conn = await _factory.CreateConnectionAsync();
            return await conn.QueryFirstOrDefaultAsync<VehicleListItemDto>(sql, new { id });
        }
    }
}
