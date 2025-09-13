using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RentCar.Web.Data;
using RentCar.Web.Domain;
using RentCar.Areas.Admin.Models;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace RentCar.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class ReservationsController : Controller
    {
        private readonly SchemaDbContext _context;

        public ReservationsController(SchemaDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var reservations = await _context.Reservations
                .Include(r => r.Vehicle)
                .Include(r => r.PickupBranch)

                .OrderByDescending(r => r.CreatedAt)
                .Select(r => new ReservationAdminVm
                {
                    Id = r.Id,
                    CustomerName = "Müşteri #" + r.UserId,
                    CustomerEmail = "musteri@" + r.UserId + ".com",
                    VehicleBrand = r.Vehicle.Brand,
                    VehicleModel = r.Vehicle.Model,
                    VehiclePlate = r.Vehicle.Plate,
                    BranchName = r.PickupBranch.Name,
                    StartDate = r.StartAt,
                    EndDate = r.EndAt,
                    Duration = r.Days,
                    TotalAmount = r.PriceTotal,
                    Status = r.Status,
                    CreatedAt = r.CreatedAt
                })
                .ToListAsync();

            ViewData["Title"] = "Tüm Rezervasyonlar";
            return View(reservations);
        }

        public async Task<IActionResult> Pending()
        {
            var pendingReservations = await _context.Reservations
                .Include(r => r.Vehicle)
                .Include(r => r.PickupBranch)
                .Where(r => r.Status == "Pending")
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();

            ViewData["Title"] = "Bekleyen Onaylar";
            return View(pendingReservations);
        }

        [HttpPost]
        public async Task<IActionResult> Approve(int id)
        {
            try
            {
                var reservation = await _context.Reservations.FindAsync(id);
                if (reservation == null)
                {
                    return Json(new { success = false, message = "Rezervasyon bulunamadı." });
                }

                reservation.Status = "Paid";
                await _context.SaveChangesAsync();
                
                return Json(new { success = true, message = "Rezervasyon başarıyla onaylandı." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Bir hata oluştu: " + ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> Reject(int id, string reason = "")
        {
            try
            {
                var reservation = await _context.Reservations.FindAsync(id);
                if (reservation == null)
                {
                    return Json(new { success = false, message = "Rezervasyon bulunamadı." });
                }

                reservation.Status = "Cancelled";
                await _context.SaveChangesAsync();
                
                return Json(new { success = true, message = "Rezervasyon reddedildi." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Bir hata oluştu: " + ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> Complete(int id)
        {
            var reservation = await _context.Reservations.FindAsync(id);
            if (reservation == null)
            {
                return NotFound();
            }

            reservation.Status = "Completed";
            await _context.SaveChangesAsync();
            
            TempData["success"] = "Rezervasyon tamamlandı.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Details(int id)
        {
            var reservation = await _context.Reservations
                .Include(r => r.Vehicle)
                .Include(r => r.PickupBranch)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (reservation == null)
            {
                return NotFound();
            }

            ViewData["Title"] = "Rezervasyon Detayı";
            return View(reservation);
        }
    }
}
