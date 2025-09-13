namespace RentCar.Web.Models
{
    public class ReservationSummaryVm
    {
        public int VehicleId { get; set; }
        public string Title { get; set; } = "";
        public string Plate { get; set; } = "";
        public string City { get; set; } = "";
        public string BranchName { get; set; } = "";
        public decimal DailyPrice { get; set; }
        public string? CoverUrl { get; set; }

        public DateTime Start { get; set; }
        public DateTime End { get; set; }
        public int Days { get; set; }
        public decimal Total { get; set; }
    }
}
