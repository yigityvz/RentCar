using Microsoft.AspNetCore.Mvc;

namespace RentCar.Web.Domain;
public class VehicleDamage
{
    public int Id { get; set; }
    public int VehicleId { get; set; }
    public Vehicle? Vehicle { get; set; }
    public int DamageTypeId { get; set; }
    public DamageType? DamageType { get; set; }
    public string Severity { get; set; } = "Minor"; // Minor/Moderate/Major/Critical
    public string Status { get; set; } = "Open";    // Open/Resolved
    public bool CustomerVisible { get; set; } = true;
    public bool BlocksAvailability { get; set; }     // kritiklerde true
    public string? Part { get; set; }                // “ön tampon” vb.
    public string? Note { get; set; }
    public DateTime FoundAt { get; set; } = DateTime.UtcNow;
    public DateTime? ResolvedAt { get; set; }
    public ICollection<VehicleDamageImage> Images { get; set; } = new List<VehicleDamageImage>();
}

