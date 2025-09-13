namespace RentCar.Web.Models
{
    public class CarSearchVm
    {
        public string? City { get; set; }
        public DateTime? Start { get; set; }
        public DateTime? End { get; set; }
        public string? Brand { get; set; }

        // Sayfalama
        public int CurrentPage { get; set; } = 1;
        public int PageSize { get; set; } = 6;
        public int TotalPages { get; set; }
        public int TotalCars { get; set; }

        // Liste view'ının render ettiği veri
        public List<RentCar.Web.Infrastructure.Repositories.VehicleListItemDto> Cars { get; set; }
            = new();
    }
}
