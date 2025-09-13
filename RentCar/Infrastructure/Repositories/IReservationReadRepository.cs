using System.Collections.Generic;
using System.Threading.Tasks;
using RentCar.Web.Models;

namespace RentCar.Web.Infrastructure.Repositories
{
    public interface IReservationReadRepository
    {
        Task<List<ReservationListItemVm>> GetForUserAsync(int userId);
        Task<List<dynamic>> GetUserReservationsAsync(int userId);
        Task<dynamic> GetUserReservationByIdAsync(int userId, int reservationId);
    }
}