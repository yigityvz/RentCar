using Microsoft.AspNetCore.Mvc;

namespace RentCar.Web.Domain;
public class MaintenanceRecord
{
    public int Id { get; set; }
    public int VehicleId { get; set; }
    public Vehicle? Vehicle { get; set; }
    public DateTime FromDate { get; set; }
    public DateTime ToDate { get; set; }
    public string? Type { get; set; }  // Service/Cleaning/Blocked
    public string? Note { get; set; }
}

