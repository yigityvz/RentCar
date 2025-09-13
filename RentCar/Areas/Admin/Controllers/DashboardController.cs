using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RentCar.Web.Data;
using RentCar.Web.Domain;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace RentCar.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class DashboardController : Controller
    {
        private readonly SchemaDbContext _context;

        public DashboardController(SchemaDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            try
            {
                // Gerçek verileri veritabanından çek
                var totalVehicles = await _context.Vehicles.CountAsync();
                var activeReservations = await _context.Reservations
                    .Where(r => r.Status == "Pending" || r.Status == "Paid")
                    .CountAsync();
                var totalCustomers = await _context.AppUsers.CountAsync();
                var monthlyRevenue = await _context.Reservations
                    .Where(r => r.Status == "Completed" && 
                               r.CreatedAt >= DateTime.UtcNow.AddMonths(-1))
                    .SumAsync(r => r.PriceTotal);

                ViewBag.DashboardStats = new
                {
                    TotalVehicles = totalVehicles,
                    ActiveReservations = activeReservations,
                    TotalCustomers = totalCustomers,
                    MonthlyRevenue = monthlyRevenue
                };

                return View();
            }
            catch
            {
                // Hata durumunda varsayılan değerler
                ViewBag.DashboardStats = new
                {
                    TotalVehicles = 0,
                    ActiveReservations = 0,
                    TotalCustomers = 0,
                    MonthlyRevenue = 0
                };
                return View();
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetDashboardData()
        {
            try
            {
                // Gerçek verileri veritabanından çek
                var totalVehicles = await _context.Vehicles.CountAsync();
                var activeReservations = await _context.Reservations
                    .Where(r => r.Status == "Pending" || r.Status == "Paid")
                    .CountAsync();
                var totalCustomers = await _context.AppUsers.CountAsync();
                var monthlyRevenue = await _context.Reservations
                    .Where(r => r.Status == "Completed" && 
                               r.CreatedAt >= DateTime.UtcNow.AddMonths(-1))
                    .SumAsync(r => r.PriceTotal);

                // Son 7 günlük rezervasyon verileri
                var last7Days = Enumerable.Range(0, 7)
                    .Select(i => DateTime.UtcNow.AddDays(-i).Date)
                    .Reverse()
                    .ToList();

                var dailyReservations = await _context.Reservations
                    .Where(r => r.CreatedAt >= DateTime.UtcNow.AddDays(-6))
                    .GroupBy(r => r.CreatedAt.Date)
                    .Select(g => new { Date = g.Key, Count = g.Count() })
                    .ToListAsync();

                var dailyRevenue = await _context.Reservations
                    .Where(r => r.Status == "Completed" && 
                               r.CreatedAt >= DateTime.UtcNow.AddDays(-6))
                    .GroupBy(r => r.CreatedAt.Date)
                    .Select(g => new { Date = g.Key, Revenue = g.Sum(r => r.PriceTotal) })
                    .ToListAsync();

                // Grafik verileri
                var reservationSeries = last7Days.Select(date => 
                    dailyReservations.FirstOrDefault(d => d.Date == date)?.Count ?? 0).ToArray();
                
                var revenueSeries = last7Days.Select(date => 
                    dailyRevenue.FirstOrDefault(d => d.Date == date)?.Revenue ?? 0).ToArray();

                // Şube bazında rezervasyon sayıları (Aylık)
                var monthlyBranchReservations = await _context.Reservations
                    .Include(r => r.PickupBranch)
                    .Where(r => r.CreatedAt >= DateTime.UtcNow.AddMonths(-8))
                    .GroupBy(r => new { 
                        Month = r.CreatedAt.Month, 
                        Branch = r.PickupBranch != null ? r.PickupBranch.Name : "Bilinmeyen" 
                    })
                    .Select(g => new { 
                        Month = g.Key.Month, 
                        Branch = g.Key.Branch, 
                        Count = g.Count() 
                    })
                    .ToListAsync();

                // Aylık verileri hazırla
                var months = Enumerable.Range(0, 8)
                    .Select(i => DateTime.UtcNow.AddMonths(-i))
                    .Reverse()
                    .Select(d => d.ToString("MMM", new System.Globalization.CultureInfo("tr-TR")))
                    .ToArray();

                // Online ve Offline rezervasyonları ayır
                var onlineReservations = new int[8];
                var offlineReservations = new int[8];

                for (int i = 0; i < 8; i++)
                {
                    var month = DateTime.UtcNow.AddMonths(-7 + i).Month;
                    
                    // Online rezervasyonlar (web üzerinden)
                    onlineReservations[i] = monthlyBranchReservations
                        .Where(r => r.Month == month && r.Branch != "Bilinmeyen")
                        .Sum(r => r.Count);

                    // Offline rezervasyonlar (şube üzerinden)
                    offlineReservations[i] = monthlyBranchReservations
                        .Where(r => r.Month == month && r.Branch == "Bilinmeyen")
                        .Sum(r => r.Count);
                }

                // Şube bazında toplam rezervasyon sayıları (pie chart için)
                var branchReservations = await _context.Reservations
                    .Include(r => r.PickupBranch)
                    .Where(r => r.Status == "Completed" && 
                               r.CreatedAt >= DateTime.UtcNow.AddMonths(-1))
                    .GroupBy(r => r.PickupBranch != null ? r.PickupBranch.Name : "Bilinmeyen")
                    .Select(g => new { Branch = g.Key, Count = g.Count() })
                    .OrderByDescending(x => x.Count)
                    .Take(5)
                    .ToListAsync();

                var branchNames = branchReservations.Select(x => x.Branch).ToArray();
                var branchCounts = branchReservations.Select(x => x.Count).ToArray();

                // Son rezervasyonlar
                var recentReservations = await _context.Reservations
                    .Include(r => r.Vehicle)
                    .Include(r => r.PickupBranch)
                    .OrderByDescending(r => r.CreatedAt)
                    .Take(5)
                    .Select(r => new
                    {
                        id = r.Id,
                        customer = "Müşteri #" + r.UserId,
                        date = r.CreatedAt.ToString("dd/MM/yy"),
                        vehicle = r.Vehicle != null ? $"{r.Vehicle.Brand} {r.Vehicle.Model}" : "Bilinmeyen",
                        status = r.Status
                    })
                    .ToListAsync();

                // Bekleyen rezervasyonlar
                var pendingReservations = await _context.Reservations
                    .Include(r => r.Vehicle)
                    .Where(r => r.Status == "Pending")
                    .OrderBy(r => r.CreatedAt)
                    .Take(6)
                    .Select(r => new
                    {
                        id = r.Id,
                        customerName = "Müşteri #" + r.UserId,
                        vehicleName = r.Vehicle != null ? $"{r.Vehicle.Brand} {r.Vehicle.Model}" : "Bilinmeyen Araç",
                        startDate = r.StartAt,
                        endDate = r.EndAt,
                        totalPrice = r.PriceTotal,
                        createdAt = r.CreatedAt
                    })
                    .ToListAsync();

                // En aktif şubeler
                var activeBranches = await _context.Reservations
                    .Include(r => r.PickupBranch)
                    .Where(r => r.Status == "Pending" || r.Status == "Paid")
                    .GroupBy(r => r.PickupBranch != null ? r.PickupBranch.Name : "Bilinmeyen")
                    .Select(g => new
                    {
                        name = g.Key,
                        reservations = g.Count(),
                        lastUpdate = DateTime.UtcNow.ToString("HH:mm")
                    })
                    .OrderByDescending(x => x.reservations)
                    .Take(5)
                    .ToListAsync();

                var dashboardData = new
                {
                    stats = new
                    {
                        totalVehicles = totalVehicles,
                        activeReservations = activeReservations,
                        totalCustomers = totalCustomers,
                        monthlyRevenue = monthlyRevenue
                    },
                    quickStats = new
                    {
                        totalVehicles = totalVehicles,
                        activeReservations = activeReservations,
                        pendingReservations = await _context.Reservations.CountAsync(r => r.Status == "Pending")
                    },
                    charts = new
                    {
                        overallBalance = new
                        {
                            series = new object[]
                            {
                                new { name = "Rezervasyon", data = reservationSeries },
                                new { name = "Gelir", data = revenueSeries }
                            }
                        },
                        weeklyReservations = new
                        {
                            series = reservationSeries
                        },
                        vehicleCategories = new
                        {
                            series = branchCounts,
                            labels = branchNames
                        },
                        branchReservations = new
                        {
                            months = months,
                            online = onlineReservations,
                            offline = offlineReservations
                        }
                    },
                    recentReservations = recentReservations,
                    activeBranches = activeBranches,
                    pendingReservations = pendingReservations
                };

                return Json(dashboardData);
            }
            catch
            {
                // Hata durumunda varsayılan veriler
                var defaultData = new
                {
                    stats = new
                    {
                        totalVehicles = 0,
                        activeReservations = 0,
                        totalCustomers = 0,
                        monthlyRevenue = 0
                    },
                    charts = new
                    {
                        overallBalance = new
                        {
                            series = new[]
                            {
                                new { name = "Rezervasyon", data = new int[7] },
                                new { name = "Gelir", data = new int[7] }
                            }
                        },
                        weeklyReservations = new
                        {
                            series = new int[7]
                        },
                        vehicleCategories = new
                        {
                            series = new int[0],
                            labels = new string[0]
                        }
                    },
                    recentReservations = new object[0],
                    activeBranches = new object[0]
                };

                return Json(defaultData);
            }
        }
        
        // Son rezervasyonları getir (bildirimler için)
        [HttpGet]
        public async Task<IActionResult> GetRecentReservations()
        {
            try
            {
                // Son 24 saatte yapılan rezervasyonları getir (Pending, Paid, Completed)
                var oneDayAgo = DateTime.UtcNow.AddDays(-1);
                var recentReservations = await _context.Reservations
                    .Include(r => r.Vehicle)
                    .Where(r => r.CreatedAt >= oneDayAgo && 
                               (r.Status == "Pending" || r.Status == "Paid" || r.Status == "Completed"))
                    .OrderByDescending(r => r.CreatedAt)
                    .Take(3)
                    .Select(r => new
                    {
                        id = r.Id,
                        vehicleBrand = r.Vehicle.Brand,
                        vehicleModel = r.Vehicle.Model,
                        createdAt = r.CreatedAt,
                        customerId = r.UserId,
                        status = r.Status
                    })
                    .ToListAsync();
                
                return Json(recentReservations);
            }
            catch
            {
                return Json(new List<object>());
            }
        }
        
        // Son müşteri kayıtlarını getir (bildirimler için)
        [HttpGet]
        public async Task<IActionResult> GetRecentCustomers()
        {
            try
            {
                // Son 24 saatte kayıt olan müşterileri getir
                var oneDayAgo = DateTime.UtcNow.AddDays(-1);
                var recentCustomers = await _context.AppUsers
                    .Where(u => u.CreatedAt >= oneDayAgo)
                    .OrderByDescending(u => u.CreatedAt)
                    .Take(3)
                    .Select(u => new
                    {
                        id = u.Id,
                        firstName = u.FirstName,
                        lastName = u.LastName,
                        email = u.Email,
                        createdAt = u.CreatedAt
                    })
                    .ToListAsync();
                
                return Json(recentCustomers);
            }
            catch
            {
                return Json(new List<object>());
            }
        }


    }
}
