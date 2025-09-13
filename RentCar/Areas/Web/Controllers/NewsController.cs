using Microsoft.AspNetCore.Mvc;

namespace RentCar.Areas.Web.Controllers
{
    [Area("Web")]
    public class NewsController : Controller
    {
        public IActionResult Index()
        {
            ViewData["Title"] = "Haberler";
            return View();
        }
    }
}
