using System;
using System.Threading.Tasks;

namespace RentCar.Web.Infrastructure.Repositories
{
    public interface IReservationWriteRepository
    {
        /// Pending kayıt açar. Uygun değilse InvalidOperationException atar.
        Task<int> CreatePendingAsync(int vehicleId, DateTime start, DateTime end, int userId);
        
        /// Rezervasyonu kaldır
        Task DeleteAsync(int reservationId);
    }
}
