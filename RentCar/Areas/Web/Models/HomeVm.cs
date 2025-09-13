using RentCar.Web.Infrastructure.Repositories;

namespace RentCar.Areas.Web.Models
{
    public class HomeVm
    {
        public IEnumerable<VehicleListItemDto> FeaturedCars { get; set; }
            = Enumerable.Empty<VehicleListItemDto>();
        public IEnumerable<VehicleListItemDto> PopularCars { get; set; }
            = Enumerable.Empty<VehicleListItemDto>();
    }
}
