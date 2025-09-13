using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using RentCar.Web.Data;
using RentCar.Web.Domain;

namespace RentCar.Web.Infrastructure.Repositories
{
    public class ReservationWriteRepository : IReservationWriteRepository
    {
        private readonly SchemaDbContext _db;
        public ReservationWriteRepository(SchemaDbContext db) => _db = db;

        // Yeni overload: userId ile pending rezervasyon
        public async Task<int> CreatePendingAsync(int vehicleId, DateTime start, DateTime end, int userId)
        {
            try
            {
                if (end <= start)
                    throw new InvalidOperationException("Bitiş tarihi başlangıçtan sonra olmalıdır.");

                // Araç var mı?
                var vehicleExists = await _db.Set<Vehicle>()
                                             .AsNoTracking()
                                             .AnyAsync(v => v.Id == vehicleId);
                if (!vehicleExists)
                    throw new InvalidOperationException("Araç bulunamadı.");

                // Çakışma kontrolü (Pending/Approved vb. duruma göre genişletebilirsin)
                var overlaps = await _db.Set<Reservation>().AsNoTracking().AnyAsync(r =>
                    r.VehicleId == vehicleId &&
                    r.Status != "Cancelled" &&
                    r.Status != "Rejected" &&
                    // [start,end) ile [r.StartAt,r.EndAt) kesişiyor mu?
                    start < r.EndAt && end > r.StartAt
                );
                if (overlaps)
                    throw new InvalidOperationException("Seçilen tarihlerde araç uygun değil.");

                // Gün sayısı
                var days = Math.Max(1, (int)Math.Ceiling((end - start).TotalDays));

                // Araç bilgilerini al
                var vehicle = await _db.Set<Vehicle>()
                                       .AsNoTracking()
                                       .FirstOrDefaultAsync(v => v.Id == vehicleId);
                if (vehicle == null)
                    throw new InvalidOperationException("Araç bulunamadı.");

                // Şube bilgilerini al (araç hangi şubede ise)
                var branch = await _db.Set<Branch>()
                                      .AsNoTracking()
                                      .FirstOrDefaultAsync(b => b.Id == vehicle.CurrentBranchId);
                if (branch == null)
                    throw new InvalidOperationException("Şube bilgisi bulunamadı.");

                var rsv = new Reservation
                {
                    VehicleId = vehicleId,
                    PickupBranchId = branch.Id,      // Alış şubesi
                    DropoffBranchId = branch.Id,     // Bırakış şubesi (aynı)
                    StartAt = start,
                    EndAt = end,
                    Days = days,
                    Status = "Pending",
                    PriceDailySnapshot = vehicle.DailyPrice, // Araçtan gerçek fiyatı al
                    PriceTotal = vehicle.DailyPrice * days,
                    UserId = userId
                };

                _db.Add(rsv);
                
                // Değişiklikleri kaydet
                var result = await _db.SaveChangesAsync();
                
                if (result <= 0)
                {
                    throw new InvalidOperationException("Rezervasyon oluşturulamadı. SaveChanges başarısız.");
                }
                
                return rsv.Id;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Repository CreatePendingAsync hatası: {ex.Message}");
                throw;
            }
        }
        
        /// Rezervasyonu kaldır
        public async Task DeleteAsync(int reservationId)
        {
            try
            {
                // Rezervasyonu bul
                var reservation = await _db.Set<Reservation>()
                                          .FirstOrDefaultAsync(r => r.Id == reservationId);
                
                if (reservation == null)
                    throw new InvalidOperationException("Rezervasyon bulunamadı.");
                
                // Sadece belirli durumlardaki rezervasyonlar kaldırılabilir
                if (reservation.Status != "Cancelled" && 
                    reservation.Status != "Rejected" && 
                    reservation.Status != "Completed")
                {
                    throw new InvalidOperationException("Bu rezervasyon henüz kaldırılamaz.");
                }
                
                // Rezervasyonu kaldır
                _db.Remove(reservation);
                
                // Değişiklikleri kaydet ve sonucu kontrol et
                var result = await _db.SaveChangesAsync();
                
                if (result <= 0)
                {
                    throw new InvalidOperationException("Rezervasyon kaldırılamadı. SaveChanges başarısız.");
                }
                
                // Debug için log
                Console.WriteLine($"Repository: Rezervasyon {reservationId} başarıyla kaldırıldı. SaveChanges sonucu: {result}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Repository DeleteAsync hatası: {ex.Message}");
                throw;
            }
        }
    }
}
