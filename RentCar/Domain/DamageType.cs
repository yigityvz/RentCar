using Microsoft.AspNetCore.Mvc;

namespace RentCar.Web.Domain;
public class DamageType
{
    public int Id { get; set; }
    public string Code { get; set; } = null!;
    public string Name { get; set; } = null!;
    public string Category { get; set; } = "Cosmetic"; // SafetyCritical/Functional/Cosmetic
    public bool DefaultCustomerVisible { get; set; } = true;
}

