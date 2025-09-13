using Microsoft.AspNetCore.Mvc;
using RentCar.Infrastructure.Repositories.Admin;
using RentCar.Areas.Web.Models;
using RentCar.Web.Infrastructure.Repositories;
using System.Text.Json;

namespace RentCar.Areas.Web.Controllers
{
    [Area("Web")]
    public class HomeController : Controller
    {
        private readonly IBranchRepository _branches;
        private readonly IVehicleReadRepository _vehicles;

        public HomeController(IBranchRepository branches, IVehicleReadRepository vehicles)
        {
            _branches = branches;
            _vehicles = vehicles;
        }

        public async Task<IActionResult> Index()
        {
            var list = await _branches.GetAllAsync();          // IRepository’den geliyor
            ViewBag.Cities = list.GroupBy(x => x.City)
                                   .Select(g => g.Key)
                                   .OrderBy(x => x)
                                   .ToList();
            ViewBag.Branches = list;

            // front-end tarafında kolay kullanmak için JSON
            ViewBag.BranchesJson = JsonSerializer.Serialize(
                list.Select(b => new { b.Id, b.City, b.Name })
            );

            var featured = await _vehicles.GetByCityAsync(city: null, take: 9);
            var popular = await _vehicles.GetByCityAsync(city: null, take: 3); // Popüler araçlar için 3 tane
            
            var vm = new HomeVm { 
                FeaturedCars = featured,
                PopularCars = popular
            };
            return View(vm);
        }

        public IActionResult About()
        {
            return View();
        }

        public IActionResult Services()
        {
            return View();
        }

        public IActionResult Contact()
        {
            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        public IActionResult Terms()
        {
            return View();
        }
    }
}
