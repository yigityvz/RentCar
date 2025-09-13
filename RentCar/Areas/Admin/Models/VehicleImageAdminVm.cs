namespace RentCar.Areas.Admin.Models
{
    public class VehicleImageAdminVm
    {
        public int Id { get; set; }
        public int VehicleId { get; set; }
        public string PathOrUrl { get; set; } = "";
        public bool IsCover { get; set; }
        public int? SortOrder { get; set; }
    }
}
