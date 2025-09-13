using Microsoft.AspNetCore.Mvc;
using Dapper;
using RentCar.Web.Infrastructure.Database;
using Microsoft.AspNetCore.SignalR;
using RentCar.Hubs;

namespace RentCar.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Route("Admin/[controller]")]
    public class PaymentApprovalController : Controller
    {
        private readonly IDbConnectionFactory _factory;
        private readonly IHubContext<PaymentHub> _hubContext;

        public PaymentApprovalController(IDbConnectionFactory factory, IHubContext<PaymentHub> hubContext)
        {
            _factory = factory;
            _hubContext = hubContext;
        }

        // Bekleyen ödemeleri listele
        [HttpGet("Pending")]
        public async Task<IActionResult> Pending()
        {
            using var conn = await _factory.CreateConnectionAsync();
            
            var sql = @"
SELECT 
    pt.Id,
    pt.ReservationId,
    pt.Provider,
    pt.ConversationId,
    pt.Status,
    pt.CreatedAt,
    r.StartAt,
    r.EndAt,
    r.PriceTotal,
    v.Brand,
    v.Model,
    v.Plate,
    b.Name AS BranchName,
    b.City
FROM PaymentTransactions pt
JOIN Reservations r ON r.Id = pt.ReservationId
JOIN Vehicles v ON v.Id = r.VehicleId
JOIN Branches b ON b.Id = r.PickupBranchId
WHERE pt.Status = 'Init' OR pt.Status = 'Pending'
ORDER BY pt.CreatedAt DESC";

            var pendingPayments = await conn.QueryAsync(sql);
            return View(pendingPayments);
        }

        // Ödeme onayla
        [HttpPost("Approve")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int paymentId)
        {
            using var conn = await _factory.CreateConnectionAsync();
            
            // Ödeme durumunu güncelle
            await conn.ExecuteAsync(@"
UPDATE PaymentTransactions 
SET Status = 'Approved', UpdatedAt = UTC_TIMESTAMP()
WHERE Id = @paymentId", new { paymentId });

            // Rezervasyon durumunu güncelle
            var reservationId = await conn.ExecuteScalarAsync<int>(
                "SELECT ReservationId FROM PaymentTransactions WHERE Id = @paymentId", 
                new { paymentId });

            await conn.ExecuteAsync(@"
UPDATE Reservations 
SET Status = 'Approved', UpdatedAt = UTC_TIMESTAMP()
WHERE Id = @reservationId", new { reservationId });

            // SignalR ile admin paneline bildirim gönder
            await _hubContext.Clients.Group("AdminGroup").SendAsync("ReceivePaymentStatusUpdate", new
            {
                ReservationId = reservationId,
                Status = "Approved",
                Message = "Ödeme onaylandı",
                Timestamp = DateTime.UtcNow
            });

            TempData["success"] = "Ödeme başarıyla onaylandı.";
            return RedirectToAction("Pending");
        }

        // Ödeme reddet
        [HttpPost("Reject")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(int paymentId, string reason)
        {
            using var conn = await _factory.CreateConnectionAsync();
            
            // Ödeme durumunu güncelle
            await conn.ExecuteAsync(@"
UPDATE PaymentTransactions 
SET Status = 'Rejected', UpdatedAt = UTC_TIMESTAMP()
WHERE Id = @paymentId", new { paymentId });

            // Rezervasyon durumunu güncelle
            var reservationId = await conn.ExecuteScalarAsync<int>(
                "SELECT ReservationId FROM PaymentTransactions WHERE Id = @paymentId", 
                new { paymentId });

            await conn.ExecuteAsync(@"
UPDATE Reservations 
SET Status = 'Cancelled', UpdatedAt = UTC_TIMESTAMP()
WHERE Id = @reservationId", new { reservationId });

            // SignalR ile admin paneline bildirim gönder
            await _hubContext.Clients.Group("AdminGroup").SendAsync("ReceivePaymentStatusUpdate", new
            {
                ReservationId = reservationId,
                Status = "Rejected",
                Message = $"Ödeme reddedildi: {reason}",
                Timestamp = DateTime.UtcNow
            });

            TempData["success"] = "Ödeme reddedildi.";
            return RedirectToAction("Pending");
        }

        // Ödeme detayları
        [HttpGet("Details/{id}")]
        public async Task<IActionResult> Details(int id)
        {
            using var conn = await _factory.CreateConnectionAsync();
            
            var sql = @"
SELECT 
    pt.*,
    r.StartAt,
    r.EndAt,
    r.PriceTotal,
    r.Days,
    v.Brand,
    v.Model,
    v.Plate,
    v.Year,
    v.FuelType,
    v.Transmission,
    b.Name AS BranchName,
    b.City,
    b.Address
FROM PaymentTransactions pt
JOIN Reservations r ON r.Id = pt.ReservationId
JOIN Vehicles v ON v.Id = r.VehicleId
JOIN Branches b ON b.Id = r.PickupBranchId
WHERE pt.Id = @id";

            var payment = await conn.QueryFirstOrDefaultAsync(sql, new { id });
            if (payment == null) return NotFound();

            return View(payment);
        }
    }
}
