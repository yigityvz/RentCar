using Microsoft.AspNetCore.Mvc;

namespace RentCar.Web.Domain;
public class VehicleImage
{
    public int Id { get; set; }
    public int VehicleId { get; set; }
    public Vehicle? Vehicle { get; set; }
    public string PathOrUrl { get; set; } = null!;
    public bool IsCover { get; set; }
    public int SortOrder { get; set; }
}

