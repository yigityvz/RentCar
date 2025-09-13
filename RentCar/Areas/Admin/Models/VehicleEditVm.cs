namespace RentCar.Areas.Admin.Models
{
    public class VehicleEditVm
    {
        public int? Id { get; set; }
        public int CurrentBranchId { get; set; }

        public string Plate { get; set; } = "";

        public string Brand { get; set; } = "";
        public string Model { get; set; } = "";
        public int? Year { get; set; }
        public string? GearType { get; set; }
        public string? FuelType { get; set; }
        public int? Seats { get; set; }

        public decimal DailyPrice { get; set; }
        public string Status { get; set; } = "Active";
    }
}
