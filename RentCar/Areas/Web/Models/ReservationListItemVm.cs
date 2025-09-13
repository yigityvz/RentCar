using System;

namespace RentCar.Web.Models
{
    public class ReservationListItemVm
    {
        public int Id { get; set; }
        public string VehicleTitle { get; set; } = null!;
        public string Plate { get; set; } = null!;
        public DateTime StartAt { get; set; }
        public DateTime EndAt { get; set; }
        public int Days { get; set; }
        public decimal Total { get; set; }
        public string Status { get; set; } = null!;
        public string? CoverUrl { get; set; }
        public string BranchName { get; set; } = null!;
        public string City { get; set; } = null!;
    }
}
