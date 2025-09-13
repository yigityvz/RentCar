namespace RentCar.Web.Models
{
    public class VehicleDetailsVm
    {
        public int Id { get; set; }
        public string Title { get; set; } = "";
        public string Plate { get; set; } = "";
        public int Year { get; set; }
        public string? BodyType { get; set; }
        public string? GearType { get; set; }
        public string? FuelType { get; set; }
        public int Seats { get; set; }
        public string? LuggageCapacity { get; set; }
        public decimal DailyPrice { get; set; }
        public string City { get; set; } = "";
        public string BranchName { get; set; } = "";

        public List<string> Images { get; set; } = new();
        public List<(string TypeName, string Severity, string? Part, string? Note)> Damages { get; set; } = new();

        // aramadan geldiyse tarihler
        public DateTime? Start { get; set; }
        public DateTime? End { get; set; }
    }
}

