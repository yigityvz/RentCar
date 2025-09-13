namespace RentCar.Web.Domain;

public class Reservation
{
    public int Id { get; set; }
    public int VehicleId { get; set; }
    public Vehicle? Vehicle { get; set; }

    public int PickupBranchId { get; set; }
    public Branch? PickupBranch { get; set; }

    public int DropoffBranchId { get; set; } // MVP: pickup = dropoff
    public Branch? DropoffBranch { get; set; }

    public DateTime StartAt { get; set; }   // UTC önerilir
    public DateTime EndAt { get; set; }

    public int Days { get; set; }           // pratik olsun diye snapshot
    public decimal PriceDailySnapshot { get; set; }
    public decimal PriceTotal { get; set; }

    // Pending: ödeme başlamış/bekliyor, Paid: ücret alındı,
    // Cancelled: iptal, Completed: teslim edilip bitti
    public string Status { get; set; } = "Pending";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public int UserId { get; set; }
}
