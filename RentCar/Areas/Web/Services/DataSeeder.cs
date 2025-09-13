using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using RentCar.Web.Data;
using RentCar.Web.Domain;
using System.Data;
using Dapper;

namespace RentCar.Web.Services
{
    public class DataSeeder
    {
        private readonly SchemaDbContext _db;
        private readonly PasswordHasher<AppUser> _hasher = new();

        public DataSeeder(SchemaDbContext db) => _db = db;

        public async Task SeedAsync()
        {
            await _db.Database.MigrateAsync();

            // Admin yoksa ekle
            if (!await _db.AppUsers.AnyAsync(u => u.IsAdmin))
            {
                var admin = new AppUser { Username = "admin", IsAdmin = true };
                admin.PasswordHash = _hasher.HashPassword(admin, "12345678");
                _db.AppUsers.Add(admin);
            }

            // Örnek müşteri yoksa ekle
            if (!await _db.AppUsers.AnyAsync(u => !u.IsAdmin && u.Username == "müşteri"))
            {
                var user = new AppUser { Username = "müşteri", IsAdmin = false };
                user.PasswordHash = _hasher.HashPassword(user, "12345678");
                _db.AppUsers.Add(user);
            }

            await SeedVehiclesAsync();

            await _db.SaveChangesAsync();
        }

        private async Task SeedVehiclesAsync()
        {
            using var connection = _db.Database.GetDbConnection();
            
            // Önce şube kontrolü
            var branchExists = await connection.QueryFirstOrDefaultAsync<int>(
                "SELECT COUNT(*) FROM Branches LIMIT 1");
            
            if (branchExists == 0)
            {
                // Varsayılan şube ekle
                await connection.ExecuteAsync(@"
                    INSERT INTO Branches (Name, City, Address, Phone, Email, CreatedAt) 
                    VALUES ('Merkez Şube', 'İstanbul', 'Merkez Mahallesi, No:1', '0212 123 45 67', 'info@rentcar.com', UTC_TIMESTAMP())");
            }

            var branchId = await connection.QueryFirstOrDefaultAsync<int>(
                "SELECT Id FROM Branches LIMIT 1");

            // Araç kontrolü
            var vehicleExists = await connection.QueryFirstOrDefaultAsync<int>(
                "SELECT COUNT(*) FROM Vehicles LIMIT 1");

            if (vehicleExists == 0)
            {
                // Her markadan birer tane premium araba ekle
                var vehicles = new[]
                {
                    // Audi - Premium Sedan
                    new { 
                        Brand = "Audi", 
                        Model = "A6", 
                        Plate = "34AUD001",
                        Year = 2023,
                        BodyType = "Sedan",
                        GearType = "Otomatik", 
                        FuelType = "Benzin", 
                        Seats = 5, 
                        LuggageCapacity = "520L",
                        DailyPrice = 1400, 
                        Status = "Active",
                        CurrentBranchId = branchId
                    },
                    
                    // BMW - Premium SUV
                    new { 
                        Brand = "BMW", 
                        Model = "X5", 
                        Plate = "34BMW001",
                        Year = 2023,
                        BodyType = "SUV",
                        GearType = "Otomatik", 
                        FuelType = "Dizel", 
                        Seats = 7, 
                        LuggageCapacity = "650L",
                        DailyPrice = 1600, 
                        Status = "Active",
                        CurrentBranchId = branchId
                    },
                    
                    // Mercedes-Benz - Luxury Sedan
                    new { 
                        Brand = "Mercedes-Benz", 
                        Model = "S-Class", 
                        Plate = "34MER001",
                        Year = 2023,
                        BodyType = "Sedan",
                        GearType = "Otomatik", 
                        FuelType = "Benzin", 
                        Seats = 5, 
                        LuggageCapacity = "550L",
                        DailyPrice = 2000, 
                        Status = "Active",
                        CurrentBranchId = branchId
                    },
                    
                    // Tesla - Electric SUV
                    new { 
                        Brand = "Tesla", 
                        Model = "Model X", 
                        Plate = "34TES001",
                        Year = 2023,
                        BodyType = "SUV",
                        GearType = "Otomatik", 
                        FuelType = "Elektrik", 
                        Seats = 7, 
                        LuggageCapacity = "600L",
                        DailyPrice = 1800, 
                        Status = "Active",
                        CurrentBranchId = branchId
                    },
                    
                    // Volkswagen - Premium SUV
                    new { 
                        Brand = "Volkswagen", 
                        Model = "Touareg", 
                        Plate = "34VOL001",
                        Year = 2023,
                        BodyType = "SUV",
                        GearType = "Otomatik", 
                        FuelType = "Dizel", 
                        Seats = 5, 
                        LuggageCapacity = "580L",
                        DailyPrice = 1200, 
                        Status = "Active",
                        CurrentBranchId = branchId
                    }
                };

                foreach (var vehicle in vehicles)
                {
                    // Araç ekle
                    var vehicleId = await connection.ExecuteScalarAsync<int>(@"
                        INSERT INTO Vehicles (Brand, Model, Plate, Year, BodyType, GearType, FuelType, Seats, LuggageCapacity, DailyPrice, Status, CurrentBranchId, CreatedAt) 
                        VALUES (@Brand, @Model, @Plate, @Year, @BodyType, @GearType, @FuelType, @Seats, @LuggageCapacity, @DailyPrice, @Status, @CurrentBranchId, UTC_TIMESTAMP());
                        SELECT LAST_INSERT_ID();", vehicle);

                    // Araç resimlerini ekle
                    await SeedVehicleImagesAsync(connection, vehicleId, vehicle.Brand, vehicle.Model);
                }

                Console.WriteLine($"✅ {vehicles.Length} premium araç başarıyla eklendi!");
            }
        }

        private async Task SeedVehicleImagesAsync(IDbConnection connection, int vehicleId, string brand, string model)
        {
            // Her araç için resim ekle
            var images = new[]
            {
                new { 
                    VehicleId = vehicleId, 
                    PathOrUrl = GetBrandImageUrl(brand, model, 1), 
                    IsCover = true, 
                    SortOrder = 1 
                },
                new { 
                    VehicleId = vehicleId, 
                    PathOrUrl = GetBrandImageUrl(brand, model, 2), 
                    IsCover = false, 
                    SortOrder = 2 
                },
                new { 
                    VehicleId = vehicleId, 
                    PathOrUrl = GetBrandImageUrl(brand, model, 3), 
                    IsCover = false, 
                    SortOrder = 3 
                }
            };

            foreach (var image in images)
            {
                await connection.ExecuteAsync(@"
                    INSERT INTO VehicleImages (VehicleId, PathOrUrl, IsCover, SortOrder, CreatedAt) 
                    VALUES (@VehicleId, @PathOrUrl, @IsCover, @SortOrder, UTC_TIMESTAMP())", image);
            }
        }

        private string GetBrandImageUrl(string brand, string model, int imageNumber)
        {
            // Her marka için özel resim URL'leri
            var brandImages = brand.ToLower() switch
            {
                "audi" => new[] {
                    "https://images.unsplash.com/photo-1606664515524-ed2f786a0bd6?w=800&h=600&fit=crop",
                    "https://images.unsplash.com/photo-1606664515524-ed2f786a0bd6?w=800&h=600&fit=crop&crop=entropy",
                    "https://images.unsplash.com/photo-1606664515524-ed2f786a0bd6?w=800&h=600&fit=crop&crop=center"
                },
                "bmw" => new[] {
                    "https://images.unsplash.com/photo-1555215695-3004980ad54e?w=800&h=600&fit=crop",
                    "https://images.unsplash.com/photo-1555215695-3004980ad54e?w=800&h=600&fit=crop&crop=entropy",
                    "https://images.unsplash.com/photo-1555215695-3004980ad54e?w=800&h=600&fit=crop&crop=center"
                },
                "mercedes-benz" => new[] {
                    "https://images.unsplash.com/photo-1618843479313-40f8afb4b4d8?w=800&h=600&fit=crop",
                    "https://images.unsplash.com/photo-1618843479313-40f8afb4b4d8?w=800&h=600&fit=crop&crop=entropy",
                    "https://images.unsplash.com/photo-1618843479313-40f8afb4b4d8?w=800&h=600&fit=crop&crop=center"
                },
                "tesla" => new[] {
                    "https://images.unsplash.com/photo-1536700503339-1e4b06520771?w=800&h=600&fit=crop",
                    "https://images.unsplash.com/photo-1536700503339-1e4b06520771?w=800&h=600&fit=crop&crop=entropy",
                    "https://images.unsplash.com/photo-1536700503339-1e4b06520771?w=800&h=600&fit=crop&crop=center"
                },
                "volkswagen" => new[] {
                    "https://images.unsplash.com/photo-1549317661-bd32c8ce0db2?w=800&h=600&fit=crop",
                    "https://images.unsplash.com/photo-1549317661-bd32c8ce0db2?w=800&h=600&fit=crop&crop=entropy",
                    "https://images.unsplash.com/photo-1549317661-bd32c8ce0db2?w=800&h=600&fit=crop&crop=center"
                },
                _ => new[] {
                    "https://images.unsplash.com/photo-1549317661-bd32c8ce0db2?w=800&h=600&fit=crop",
                    "https://images.unsplash.com/photo-1549317661-bd32c8ce0db2?w=800&h=600&fit=crop&crop=entropy",
                    "https://images.unsplash.com/photo-1549317661-bd32c8ce0db2?w=800&h=600&fit=crop&crop=center"
                }
            };

            return brandImages[imageNumber - 1];
        }
    }
}
