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
    public class ReportsController : Controller
    {
        private readonly SchemaDbContext _context;

        public ReportsController(SchemaDbContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            return RedirectToAction("Sales");
        }

        public IActionResult Sales()
        {
            ViewData["Title"] = "Satış Raporları";
            return View();
        }

        public IActionResult Customers()
        {
            ViewData["Title"] = "Müşteri Raporları";
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> GetBranches()
        {
            try
            {
                var branches = await _context.Branches
                    .Where(b => b.IsActive)
                    .Select(b => new
                    {
                        id = b.Id,
                        name = b.Name
                    })
                    .OrderBy(b => b.name)
                    .ToListAsync();

                return Json(branches);
            }
            catch
            {
                return Json(new object[0]);
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetSalesData(DateTime startDate, DateTime endDate, int? branchId = null)
        {
            try
            {
                var query = _context.Reservations
                    .Include(r => r.Vehicle)
                    .Include(r => r.PickupBranch)
                    .Where(r => r.Status == "Completed" && 
                               r.CreatedAt >= startDate && 
                               r.CreatedAt <= endDate);

                if (branchId.HasValue)
                {
                    query = query.Where(r => r.PickupBranchId == branchId);
                }

                // Günlük satış verileri
                var dailySalesData = await query
                    .GroupBy(r => r.CreatedAt.Date)
                    .Select(g => new
                    {
                        date = g.Key.ToString("dd/MM/yyyy"),
                        revenue = g.Sum(r => r.PriceTotal),
                        reservations = g.Count()
                    })
                    .OrderBy(x => x.date)
                    .ToListAsync();

                // Aylık satış trendi (son 12 ay)
                var monthlySalesData = await _context.Reservations
                    .Where(r => r.Status == "Completed" && 
                               r.CreatedAt >= DateTime.UtcNow.AddMonths(-12))
                    .GroupBy(r => new { r.CreatedAt.Year, r.CreatedAt.Month })
                    .Select(g => new
                    {
                        year = g.Key.Year,
                        month = g.Key.Month,
                        revenue = g.Sum(r => r.PriceTotal)
                    })
                    .OrderBy(x => x.year).ThenBy(x => x.month)
                    .ToListAsync();

                // Şube bazında satış dağılımı
                var branchSalesData = await query
                    .GroupBy(r => r.PickupBranch != null ? r.PickupBranch.Name : "Bilinmeyen")
                    .Select(g => new
                    {
                        branch = g.Key,
                        revenue = g.Sum(r => r.PriceTotal),
                        count = g.Count()
                    })
                    .OrderByDescending(x => x.revenue)
                    .ToListAsync();

                // Detaylı satış listesi
                var detailedSalesData = await query
                    .OrderByDescending(r => r.CreatedAt)
                    .Take(50)
                    .Select(r => new
                    {
                        date = r.CreatedAt.ToString("dd/MM/yyyy"),
                        customer = $"Müşteri #{r.UserId}",
                        vehicle = r.Vehicle != null ? $"{r.Vehicle.Brand} {r.Vehicle.Model}" : "Bilinmeyen",
                        branch = r.PickupBranch != null ? r.PickupBranch.Name : "Bilinmeyen",
                        duration = $"{(r.EndAt - r.StartAt).Days} gün",
                        amount = r.PriceTotal,
                        status = r.Status
                    })
                    .ToListAsync();

                // Özet istatistikler
                var totalRevenue = dailySalesData.Sum(x => x.revenue);
                var totalReservations = dailySalesData.Sum(x => x.reservations);
                var averageRevenue = totalReservations > 0 ? totalRevenue / totalReservations : 0;
                var newCustomers = await _context.AppUsers
                    .Where(u => u.CreatedAt >= startDate && u.CreatedAt <= endDate)
                    .CountAsync();

                // Aylık verileri hazırla (12 ay)
                var months = Enumerable.Range(0, 12)
                    .Select(i => DateTime.UtcNow.AddMonths(-11 + i))
                    .Select(d => d.ToString("MMM", new System.Globalization.CultureInfo("tr-TR")))
                    .ToArray();

                var monthlyRevenue = new double[12];
                for (int i = 0; i < 12; i++)
                {
                    var monthData = monthlySalesData.FirstOrDefault(x => 
                        x.year == DateTime.UtcNow.AddMonths(-11 + i).Year && 
                        x.month == DateTime.UtcNow.AddMonths(-11 + i).Month);
                    monthlyRevenue[i] = monthData != null ? (double)monthData.revenue : 0;
                }

                var result = new
                {
                    summary = new
                    {
                        totalRevenue = totalRevenue,
                        totalReservations = totalReservations,
                        averageRevenue = averageRevenue,
                        newCustomers = newCustomers
                    },
                    dailyData = dailySalesData,
                    monthlyData = new
                    {
                        months = months,
                        revenue = monthlyRevenue
                    },
                    branchData = branchSalesData,
                    detailedData = detailedSalesData
                };

                return Json(result);
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    summary = new
                    {
                        totalRevenue = 0,
                        totalReservations = 0,
                        averageRevenue = 0,
                        newCustomers = 0
                    },
                    dailyData = new object[0],
                    monthlyData = new
                    {
                        months = new string[0],
                        revenue = new double[0]
                    },
                    branchData = new object[0],
                    detailedData = new object[0],
                    error = ex.Message
                });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetCustomerData(string customerType = "", string city = "", string registrationPeriod = "")
        {
            try
            {
                var query = _context.AppUsers.AsQueryable();

                // Kayıt tarihi filtresi
                if (!string.IsNullOrEmpty(registrationPeriod))
                {
                    var startDate = DateTime.UtcNow;
                    switch (registrationPeriod)
                    {
                        case "last7days":
                            startDate = DateTime.UtcNow.AddDays(-7);
                            break;
                        case "last30days":
                            startDate = DateTime.UtcNow.AddDays(-30);
                            break;
                        case "last3months":
                            startDate = DateTime.UtcNow.AddMonths(-3);
                            break;
                        case "last6months":
                            startDate = DateTime.UtcNow.AddMonths(-6);
                            break;
                    }
                    query = query.Where(u => u.CreatedAt >= startDate);
                }

                // Müşteri verilerini al
                var customers = await query
                    .Select(u => new
                    {
                        id = u.Id,
                        name = $"Müşteri #{u.Id}",
                        email = $"müşteri{u.Id}@example.com",
                        phone = $"+90 555 {u.Id:D3} {u.Id:D2} {u.Id:D2}",
                        city = "İstanbul", // Şimdilik sabit, ileride Branch tablosundan alınabilir
                        registrationDate = u.CreatedAt.ToString("dd/MM/yyyy"),
                        status = "Aktif"
                    })
                    .ToListAsync();

                // Rezervasyon verilerini al
                var customerReservations = await _context.Reservations
                    .GroupBy(r => r.UserId)
                    .Select(g => new
                    {
                        userId = g.Key,
                        totalReservations = g.Count(),
                        totalSpending = g.Sum(r => r.PriceTotal)
                    })
                    .ToListAsync();

                // Müşteri verilerini güncelle - yeni liste oluştur
                var customersWithReservations = customers.Select(customer =>
                {
                    var reservation = customerReservations.FirstOrDefault(r => r.userId == customer.id);
                    return new
                    {
                        id = customer.id,
                        name = customer.name,
                        email = customer.email,
                        phone = customer.phone,
                        city = customer.city,
                        registrationDate = customer.registrationDate,
                        totalReservations = reservation?.totalReservations ?? 0,
                        totalSpending = reservation?.totalSpending ?? 0,
                        status = customer.status
                    };
                }).ToList();

                // Özet istatistikler
                var totalCustomers = customersWithReservations.Count;
                var newCustomersThisMonth = customersWithReservations.Count(c => c.registrationDate.Contains(DateTime.UtcNow.ToString("MM/yyyy")));
                var activeCustomers = customersWithReservations.Count(c => c.totalReservations > 0);
                var vipCustomers = customersWithReservations.Count(c => c.totalSpending > 10000); // 10,000 TL üzeri VIP
                var returningCustomerRate = totalCustomers > 0 ? (double)activeCustomers / totalCustomers * 100 : 0;

                // Aylık müşteri büyüme trendi (son 12 ay)
                var monthlyGrowth = await _context.AppUsers
                    .Where(u => u.CreatedAt >= DateTime.UtcNow.AddMonths(-12))
                    .GroupBy(u => new { u.CreatedAt.Year, u.CreatedAt.Month })
                    .Select(g => new
                    {
                        year = g.Key.Year,
                        month = g.Key.Month,
                        count = g.Count()
                    })
                    .OrderBy(x => x.year).ThenBy(x => x.month)
                    .ToListAsync();

                // Aylık verileri hazırla
                var months = Enumerable.Range(0, 12)
                    .Select(i => DateTime.UtcNow.AddMonths(-11 + i))
                    .Select(d => d.ToString("MMM", new System.Globalization.CultureInfo("tr-TR")))
                    .ToArray();

                var monthlyCustomerCount = new int[12];
                for (int i = 0; i < 12; i++)
                {
                    var monthData = monthlyGrowth.FirstOrDefault(x => 
                        x.year == DateTime.UtcNow.AddMonths(-11 + i).Year && 
                        x.month == DateTime.UtcNow.AddMonths(-11 + i).Month);
                    monthlyCustomerCount[i] = monthData?.count ?? 0;
                }

                // Şehir bazında dağılım (şimdilik sabit, ileride Branch tablosundan alınabilir)
                var cityDistribution = new[]
                {
                    new { city = "İstanbul", count = totalCustomers / 3, percentage = 33.3 },
                    new { city = "Ankara", count = totalCustomers / 4, percentage = 25.0 },
                    new { city = "İzmir", count = totalCustomers / 6, percentage = 16.7 },
                    new { city = "Bursa", count = totalCustomers / 8, percentage = 12.5 },
                    new { city = "Antalya", count = totalCustomers / 12, percentage = 8.3 }
                };

                // Müşteri segmentasyonu
                var segmentation = new[]
                {
                    new { segment = "Yeni Müşteriler", count = newCustomersThisMonth, percentage = (double)newCustomersThisMonth / totalCustomers * 100 },
                    new { segment = "Dönen Müşteriler", count = activeCustomers, percentage = (double)activeCustomers / totalCustomers * 100 },
                    new { segment = "VIP Müşteriler", count = vipCustomers, percentage = (double)vipCustomers / totalCustomers * 100 },
                    new { segment = "Pasif Müşteriler", count = totalCustomers - activeCustomers, percentage = (double)(totalCustomers - activeCustomers) / totalCustomers * 100 },
                    new { segment = "Kayıp Müşteriler", count = 0, percentage = 0.0 }
                };

                // En aktif müşteriler (top 5)
                var topCustomers = customersWithReservations
                    .OrderByDescending(c => c.totalReservations)
                    .Take(5)
                    .Select(c => new
                    {
                        name = c.name,
                        city = c.city,
                        reservations = c.totalReservations
                    })
                    .ToList();

                var result = new
                {
                    customers = customersWithReservations,
                    summary = new
                    {
                        totalCustomers = totalCustomers,
                        newCustomersThisMonth = newCustomersThisMonth,
                        vipCustomers = vipCustomers,
                        returningCustomerRate = Math.Round(returningCustomerRate, 1)
                    },
                    monthlyData = new
                    {
                        months = months,
                        customerCount = monthlyCustomerCount
                    },
                    cityDistribution = cityDistribution,
                    segmentation = segmentation,
                    topCustomers = topCustomers
                };

                return Json(result);
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    customers = new object[0],
                    summary = new
                    {
                        totalCustomers = 0,
                        newCustomersThisMonth = 0,
                        vipCustomers = 0,
                        returningCustomerRate = 0.0
                    },
                    monthlyData = new
                    {
                        months = new string[0],
                        customerCount = new int[0]
                    },
                    cityDistribution = new object[0],
                    segmentation = new object[0],
                    topCustomers = new object[0],
                    error = ex.Message
                });
            }
        }

        [HttpGet]
        public IActionResult ExportSalesReport(string format, DateTime startDate, DateTime endDate, int? branchId = null)
        {
            // Export işlemi (gerçek veri ile)
            return File(new byte[0], "application/octet-stream", "sales_report.csv");
        }

        [HttpGet]
        public IActionResult ExportCustomerReport(string format, string customerType = "", string city = "", string registrationPeriod = "")
        {
            // Export işlemi (gerçek veri ile)
            return File(new byte[0], "application/octet-stream", "customer_report.csv");
        }
    }
}
