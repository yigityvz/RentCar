namespace RentCar.Web.Models
{
    public class CarListItemVm
    {
        public int Id { get; set; }
        public string Title { get; set; } = "";
        public string? GearType { get; set; }
        public string? FuelType { get; set; }
        public int Seats { get; set; }
        public decimal DailyPrice { get; set; }
        public string City { get; set; } = "";
        public string? CoverUrl { get; set; }
    }
}
