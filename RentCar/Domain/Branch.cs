using Microsoft.AspNetCore.Mvc;

namespace RentCar.Web.Domain;
public class Branch
{
    public int Id { get; set; }
    public string City { get; set; } = null!;
    public string Name { get; set; } = null!;
    public string? Address { get; set; }
    public bool IsActive { get; set; } = true;
}

