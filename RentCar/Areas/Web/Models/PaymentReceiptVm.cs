namespace RentCar.Web.Models
{
    public class PaymentReceiptVm
    {
        public int ReservationId { get; set; }
        public string VehicleTitle { get; set; } = "";
        public string Plate { get; set; } = "";
        public string City { get; set; } = "";
        public string BranchName { get; set; } = "";
        public DateTime Start { get; set; }
        public DateTime End { get; set; }
        public int Days { get; set; }
        public decimal DailyPrice { get; set; }
        public decimal Total { get; set; }
        public string Status { get; set; } = "";
        public string? PaymentId { get; set; }
        public string? Provider { get; set; }
        public DateTime? PaidAt { get; set; }
    }
}
