using Microsoft.AspNetCore.Mvc;

namespace RentCar.Web.Domain;
public class Vehicle
{
    public int Id { get; set; }
    public string Plate { get; set; } = null!;
    public string Brand { get; set; } = null!;
    public string Model { get; set; } = null!;
    public int Year { get; set; }
    public string? BodyType { get; set; }   // Sedan/SUV/HB
    public string? GearType { get; set; }   // Otomatik/Manuel
    public string? FuelType { get; set; }   // Benzin/Dizel/Hibrit/Elektrik
    public int Seats { get; set; }
    public string? LuggageCapacity { get; set; } // Küçük/Orta/Büyük
    public decimal DailyPrice { get; set; }
    public string Status { get; set; } = "Active"; // Active/Inactive/Servicing
    public int CurrentBranchId { get; set; }
    public Branch? CurrentBranch { get; set; }
    public ICollection<VehicleImage> Images { get; set; } = new List<VehicleImage>();
    public ICollection<VehicleDamage> Damages { get; set; } = new List<VehicleDamage>();
}

