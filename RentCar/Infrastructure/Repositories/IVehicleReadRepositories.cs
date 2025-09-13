using System.Collections.Generic;
using System.Threading.Tasks;

namespace RentCar.Web.Infrastructure.Repositories
{
    public record VehicleListItemDto(
        int Id, string Brand, string Model, string? GearType, string? FuelType,
        int Seats, decimal DailyPrice, string City, string? CoverUrl
    );

    // ↓↓↓ YENİ DTO’lar (detay sayfası için)
    public record VehicleHeadDto(
        int Id, string Plate, string Brand, string Model, int Year,
        string? BodyType, string? GearType, string? FuelType,
        int Seats, string? LuggageCapacity, decimal DailyPrice,
        string City, string BranchName
    );

    public record VehicleImageDto(int Id, string PathOrUrl, bool IsCover);
    public record VehicleDamageDto(string TypeName, string Severity, string? Part, string? Note);

    public interface IVehicleReadRepository
    {
            Task<IReadOnlyList<VehicleListItemDto>> GetByCityAsync(string? city, int take = 60);
    Task<IReadOnlyList<VehicleListItemDto>> SearchAvailableAsync(string? city, DateTime start, DateTime end, int take = 60);
    Task<VehicleListItemDto?> GetByIdAsync(int id);

        // ↓↓↓ YENİ
        Task<(VehicleHeadDto? Head, IReadOnlyList<VehicleImageDto> Images, IReadOnlyList<VehicleDamageDto> Damages)>
            GetDetailsAsync(int id);
    }
}
