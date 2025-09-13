using Microsoft.AspNetCore.Mvc;

namespace RentCar.Web.Domain;
public class VehicleDamageImage
{
    public int Id { get; set; }
    public int VehicleDamageId { get; set; }
    public VehicleDamage? VehicleDamage { get; set; }
    public string PathOrUrl { get; set; } = null!;
    public bool IsCover { get; set; }
}
