using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RentCar.Infrastructure.Repositories.Admin;
using RentCar.Web.Infrastructure.Repositories;
using RentCar.Web.Models;
using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using System.Collections.Generic; // Added for List


namespace RentCar.Web.Areas.Web.Controllers
{
    [Area("Web")]
    [Route("Web/[controller]")]
    public class ReservationsController : Controller
    {
        private readonly IVehicleReadRepository _read;
        private readonly IReservationWriteRepository _write;
        private readonly IReservationReadRepository _resRead; // <-- eklendi (listem için)
        private readonly IBranchRepository _branches;
        public ReservationsController(
            IVehicleReadRepository read,
            IReservationWriteRepository write,
            IReservationReadRepository resRead, IBranchRepository branches)
        {
            _read = read;
            _write = write;
            _resRead = resRead;
            _branches = branches;
        }

        // Yardımcı: giriş yapan kullanıcının Id’si
        private int? CurrentUserId =>
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : (int?)null;

        // GET: /Web/Reservations/MyReservations
        // Kullanıcının rezervasyonlarını getir
        [Authorize]
        [HttpGet("MyReservations")]
        public async Task<IActionResult> MyReservations()
        {
            var userId = CurrentUserId;
            if (!userId.HasValue)
            {
                return Unauthorized(new { success = false, message = "Kullanıcı kimliği bulunamadı." });
            }

            try
            {
                var reservations = await _resRead.GetUserReservationsAsync(userId.Value);
                
                return Json(new { 
                    success = true, 
                    reservations = reservations 
                });
            }
            catch (Exception ex)
            {
                return Json(new { 
                    success = false, 
                    message = "Rezervasyonlar yüklenirken hata oluştu: " + ex.Message 
                });
            }
        }

        // DELETE: /Web/Reservations/Delete/{id}
        // Tek rezervasyon kaldır
        [Authorize]
        [HttpDelete("Delete/{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var userId = CurrentUserId;
            if (!userId.HasValue)
            {
                return Unauthorized(new { success = false, message = "Kullanıcı kimliği bulunamadı." });
            }

            try
            {
                // Rezervasyonun kullanıcıya ait olduğunu kontrol et
                var reservation = await _resRead.GetUserReservationByIdAsync(userId.Value, id);
                if (reservation == null)
                {
                    return NotFound(new { success = false, message = "Rezervasyon bulunamadı veya erişim izniniz yok." });
                }

                // Sadece iptal edilen, reddedilen veya tamamlanan rezervasyonlar kaldırılabilir
                if (reservation.Status != "Cancelled" && reservation.Status != "Rejected" && reservation.Status != "Completed")
                {
                    return BadRequest(new { success = false, message = "Bu rezervasyon henüz kaldırılamaz." });
                }

                // Rezervasyonu kaldır
                Console.WriteLine($"Controller: Rezervasyon {id} kaldırılmaya çalışılıyor...");
                await _write.DeleteAsync(id);
                
                // Log ekleyelim
                Console.WriteLine($"Controller: Rezervasyon {id} başarıyla kaldırıldı. Kullanıcı: {userId.Value}");
                
                return Ok(new { success = true, message = "Rezervasyon başarıyla kaldırıldı." });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Rezervasyon kaldırma hatası: {ex.Message}");
                return StatusCode(500, new { success = false, message = "Rezervasyon kaldırılırken hata oluştu: " + ex.Message });
            }
        }

        // POST: /Web/Reservations/BulkDelete
        // Toplu rezervasyon kaldır
        [Authorize]
        [HttpPost("BulkDelete")]
        public async Task<IActionResult> BulkDelete([FromBody] BulkDeleteRequest request)
        {
            var userId = CurrentUserId;
            if (!userId.HasValue)
            {
                return Unauthorized(new { success = false, message = "Kullanıcı kimliği bulunamadı." });
            }

            if (request?.Ids == null || !request.Ids.Any())
            {
                return BadRequest(new { success = false, message = "Kaldırılacak rezervasyon seçilmedi." });
            }

            try
            {
                var deletedCount = 0;
                var errors = new List<string>();

                foreach (var id in request.Ids)
                {
                    try
                    {
                        // Rezervasyonun kullanıcıya ait olduğunu kontrol et
                        var reservation = await _resRead.GetUserReservationByIdAsync(userId.Value, id);
                        if (reservation == null)
                        {
                            errors.Add($"ID {id}: Rezervasyon bulunamadı");
                            continue;
                        }

                        // Sadece iptal edilen, reddedilen veya tamamlanan rezervasyonlar kaldırılabilir
                        if (reservation.Status != "Cancelled" && reservation.Status != "Rejected" && reservation.Status != "Completed")
                        {
                            errors.Add($"ID {id}: Bu rezervasyon henüz kaldırılamaz");
                            continue;
                        }

                        // Rezervasyonu kaldır
                        await _write.DeleteAsync(id);
                        deletedCount++;
                        
                        // Log ekleyelim
                        Console.WriteLine($"Toplu silme: Rezervasyon {id} başarıyla kaldırıldı. Kullanıcı: {userId.Value}");
                    }
                    catch (Exception ex)
                    {
                        errors.Add($"ID {id}: {ex.Message}");
                    }
                }

                var message = $"{deletedCount} rezervasyon başarıyla kaldırıldı.";
                if (errors.Any())
                {
                    message += $" Hatalar: {string.Join(", ", errors)}";
                }

                return Ok(new { 
                    success = true, 
                    message = message,
                    deletedCount = deletedCount,
                    errors = errors
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Toplu kaldırma sırasında hata oluştu: " + ex.Message });
            }
        }

        // GET: /Web/Reservations/Summary?vehicleId=1&start=...&end=...
        // İnceleme sayfası -> herkes görebilir
        [AllowAnonymous]
        [HttpGet("Summary")]
        public async Task<IActionResult> Summary(int vehicleId, DateTime? start, DateTime? end)
        {
            var (head, images, _) = await _read.GetDetailsAsync(vehicleId);
            if (head is null) return NotFound();

            var requireDates = false;
            var s = start; var e = end;
            if (!s.HasValue || !e.HasValue)
            {
                requireDates = true;
                var baseTime = DateTime.Today.AddDays(1).AddHours(10);
                s = baseTime; e = baseTime.AddDays(1);
            }

            var days = Math.Max(1, (int)Math.Ceiling((e.Value - s.Value).TotalDays));

            var vm = new ReservationSummaryVm
            {
                VehicleId = head.Id,
                Title = $"{head.Brand} {head.Model}",
                Plate = head.Plate,
                City = head.City,
                BranchName = head.BranchName,
                DailyPrice = head.DailyPrice,
                CoverUrl = images.FirstOrDefault()?.PathOrUrl ?? "https://placehold.co/600x360?text=Gorsel",
                Start = s.Value,
                End = e.Value,
                Days = days,
                Total = days * head.DailyPrice
            };

            ViewBag.RequireDates = requireDates;
            return View(vm);
        }

        // POST: /Web/Reservations/Confirm
        // Sadece giriş yapmış kullanıcı -> aksi halde login’e yönlenir.
        // AJAX ise JSON ile hata dönülür.
        [ValidateAntiForgeryToken]
        [Authorize]
        [HttpPost("Confirm")]
        public async Task<IActionResult> Confirm([FromForm] int vehicleId, [FromForm] DateTime start, [FromForm] DateTime end)
        {
            // Kullanıcı Id’si
            var userId = CurrentUserId;
            if (!userId.HasValue)
            {
                if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                    return Unauthorized(new { ok = false, error = "Rezervasyon için giriş yapmalısınız." });

                // Cookie auth -> LoginPath’e (bizde “/”) challenge eder
                return Challenge();
            }

            try
            {
                // ---> REPO: kullanıcı Id’si ile pending rezervasyon oluştur
                // *** Not: Aşağıdaki imzayı repo’ya ekliyoruz (bkz. Bölüm 2)
                var reservationId = await _write.CreatePendingAsync(vehicleId, start, end, userId.Value);

                if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                    return Json(new { ok = true, reservationId });

                // Rezervasyon başarılı - başarı mesajı ile Summary'e yönlendir
                TempData["Success"] = $"Rezervasyonunuz başarıyla oluşturuldu! (ID: {reservationId})";
                return RedirectToAction("Summary", new { vehicleId, start, end });
            }
            catch (InvalidOperationException ex)
            {
                if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                    return BadRequest(new { ok = false, error = ex.Message });

                TempData["Error"] = ex.Message;
                return RedirectToAction("Summary", new { vehicleId, start, end });
            }
        }

        // GET: /Web/Reservations/My
        // Kullanıcının kendi rezervasyon listesi
        [Authorize]
        [HttpGet("My")]
        public async Task<IActionResult> My()
        {
            var userId = CurrentUserId;
            if (!userId.HasValue) return Challenge();

            var list = await _resRead.GetForUserAsync(userId.Value);
            return View(list); // Views/Web/Reservations/My.cshtml -> listeleme
        }


        [HttpGet("Search")]
        public async Task<IActionResult> Search(string? city, int? branchId, DateTime? pickup, DateTime? dropoff)
        {
            // branchId geldiyse şehrini bul
            if (string.IsNullOrWhiteSpace(city) && branchId.HasValue)
            {
                var all = await _branches.GetAllAsync();
                var br = all.FirstOrDefault(x => x.Id == branchId.Value);
                city = br?.City;
            }

            // Şehir hala boşsa ana sayfaya dön
            if (string.IsNullOrWhiteSpace(city))
            {
                TempData["Error"] = "Lütfen şehir veya şube seçin.";
                return RedirectToAction("Index", "Home", new { area = "Web" });
            }

            // CarsController.Index parametreleri: (string? city, DateTime? start, DateTime? end)
            var start = pickup;
            var end = dropoff;

            // Geçersiz tarihleri Cars’a null gönder (o da şehir bazlı liste yapar)
            if (start.HasValue && end.HasValue && end <= start) { start = null; end = null; }

            return RedirectToAction("Index", "Cars", new { area = "Web", city, start, end });
        }

    }

    // === TOPLU KALDIRMA REQUEST MODELİ ===
    public class BulkDeleteRequest
    {
        public List<int> Ids { get; set; } = new List<int>();
    }
}
