namespace RentCar.Areas.Admin.Models
{
    public class VehicleListItemAdminVm
    {
        public int Id { get; set; }
        public string Plate { get; set; } = "";
        public string Brand { get; set; } = "";
        public string Model { get; set; } = "";
        public string City { get; set; } = "";
        public decimal DailyPrice { get; set; }
        public string Status { get; set; } = "";
    }
}
