using Microsoft.AspNetCore.Mvc;
using RentCar.Web.Infrastructure.Repositories;
using RentCar.Web.Models;

namespace RentCar.Areas.Web.Controllers
{
    [Area("Web")]
    public class CarsController : Controller
    {
        private readonly IVehicleReadRepository _repo;
        public CarsController(IVehicleReadRepository repo) => _repo = repo;

        // /Web/Cars?city=...&start=...&end=...&gearType=...&fuelType=...&seats=...&minPrice=...&maxPrice=...&sort=...&brand=...&page=...
        public async Task<IActionResult> Index(string? city, DateTime? start, DateTime? end, 
            string? gearType, string? fuelType, string? seats, int? minPrice, int? maxPrice, string? sort, string? brand, int page = 1)
        {
            List<VehicleListItemDto> cars;

            // Tarih geçersiz veya yoksa: uygunluk filtresi olmadan, şehre göre tüm aktif araçlar
            if (!start.HasValue || !end.HasValue || end <= start)
            {
                cars = (await _repo.GetByCityAsync(city, take: 1000)).ToList();
            }
            else
            {
                cars = (await _repo.SearchAvailableAsync(city, start.Value, end.Value, take: 1000)).ToList();
            }

            // Filtreleme işlemi
            if (!string.IsNullOrEmpty(gearType))
            {
                cars = cars.Where(c => c.GearType?.Equals(gearType, StringComparison.OrdinalIgnoreCase) == true).ToList();
            }

            if (!string.IsNullOrEmpty(fuelType))
            {
                cars = cars.Where(c => c.FuelType?.Equals(fuelType, StringComparison.OrdinalIgnoreCase) == true).ToList();
            }

            if (!string.IsNullOrEmpty(seats))
            {
                switch (seats)
                {
                    case "2-4":
                        cars = cars.Where(c => c.Seats >= 2 && c.Seats <= 4).ToList();
                        break;
                    case "5-6":
                        cars = cars.Where(c => c.Seats >= 5 && c.Seats <= 6).ToList();
                        break;
                    case "7+":
                        cars = cars.Where(c => c.Seats >= 7).ToList();
                        break;
                }
            }

            if (minPrice.HasValue)
            {
                cars = cars.Where(c => c.DailyPrice >= minPrice.Value).ToList();
            }

            if (maxPrice.HasValue)
            {
                cars = cars.Where(c => c.DailyPrice <= maxPrice.Value).ToList();
            }

            // Marka filtresi
            if (!string.IsNullOrEmpty(brand))
            {
                cars = cars.Where(c => c.Brand?.Equals(brand, StringComparison.OrdinalIgnoreCase) == true).ToList();
            }

            // Sıralama işlemi
            switch (sort?.ToLowerInvariant())
            {
                case "price_asc":
                    cars = cars.OrderBy(c => c.DailyPrice).ToList();
                    break;
                case "price_desc":
                    cars = cars.OrderByDescending(c => c.DailyPrice).ToList();
                    break;
                case "year_desc":
                    // Year özelliği yoksa Brand'e göre sırala
                    cars = cars.OrderBy(c => c.Brand).ToList();
                    break;
                case "year_asc":
                    // Year özelliği yoksa Brand'e göre sırala
                    cars = cars.OrderBy(c => c.Brand).ToList();
                    break;
                case "brand_asc":
                    cars = cars.OrderBy(c => c.Brand).ToList();
                    break;
                default:
                    // Varsayılan sıralama: fiyata göre
                    cars = cars.OrderBy(c => c.DailyPrice).ToList();
                    break;
            }

            // Sayfalama işlemi
            const int pageSize = 6;
            var totalCars = cars.Count;
            var totalPages = (int)Math.Ceiling((double)totalCars / pageSize);
            
            // Sayfa numarasını kontrol et
            if (page < 1) page = 1;
            if (page > totalPages) page = totalPages;
            
            // Sayfa için araçları al
            var pagedCars = cars
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            var vm = new CarSearchVm
            {
                City = city,
                Start = start,
                End = end,
                Brand = brand,
                Cars = pagedCars,
                CurrentPage = page,
                PageSize = pageSize,
                TotalPages = totalPages,
                TotalCars = totalCars
            };

            // Seçili filtreleri ViewBag ile view'a gönder
            ViewBag.SelectedGear = gearType;
            ViewBag.SelectedFuel = fuelType;
            ViewBag.SelectedSeats = seats;
            ViewBag.MinPrice = minPrice;
            ViewBag.MaxPrice = maxPrice;
            ViewBag.SelectedSort = sort;

            return View(vm);
        }

        // /Web/Cars/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var carDetails = await _repo.GetDetailsAsync(id);
            if (carDetails.Head == null)
            {
                return NotFound();
            }

            return View(carDetails);
        }
    }
}
