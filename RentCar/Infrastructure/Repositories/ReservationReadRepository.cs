using System;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using RentCar.Web.Data;
using RentCar.Web.Domain;
using RentCar.Web.Models;

namespace RentCar.Web.Infrastructure.Repositories
{
    public class ReservationReadRepository : IReservationReadRepository
    {
        private readonly SchemaDbContext _db;
        public ReservationReadRepository(SchemaDbContext db) => _db = db;

        public async Task<List<ReservationListItemVm>> GetForUserAsync(int userId)
        {
            // Vehicle, şube ve varsa ilk görsel ile birlikte getiriyoruz
            var items = await
                (from r in _db.Set<Reservation>().AsNoTracking()
                 join v in _db.Set<Vehicle>().AsNoTracking()
                      on r.VehicleId equals v.Id
                 join b in _db.Set<Branch>().AsNoTracking()
                      on r.PickupBranchId equals b.Id
                 // left join: ilk görsel (varsa)
                 from img in _db.Set<VehicleImage>().AsNoTracking()
                                .Where(i => i.VehicleId == v.Id)
                                .OrderBy(i => i.Id).Take(1).DefaultIfEmpty()
                 where r.UserId == userId
                 orderby r.StartAt descending
                 select new
                 {
                     r.Id,
                     v.Brand,
                     v.Model,
                     v.Plate,
                     r.StartAt,
                     r.EndAt,
                     r.PriceTotal,
                     r.Status,
                     Cover = img != null ? img.PathOrUrl : null,
                     BranchName = b.Name,
                     City = b.City
                 })
                .ToListAsync();

            // Gün sayısını provider bağımlılığı olmadan hesaplayalım
            var result = items.Select(x => new ReservationListItemVm
            {
                Id = x.Id,
                VehicleTitle = $"{x.Brand} {x.Model}",
                Plate = x.Plate,
                StartAt = x.StartAt,
                EndAt = x.EndAt,
                Days = Math.Max(1, (int)Math.Ceiling((x.EndAt - x.StartAt).TotalDays)),
                Total = x.PriceTotal,
                Status = x.Status,
                CoverUrl = x.Cover,
                BranchName = x.BranchName,
                City = x.City
            }).ToList();

            return result;
        }

        public async Task<List<dynamic>> GetUserReservationsAsync(int userId)
        {
            var reservations = await
                (from r in _db.Set<Reservation>().AsNoTracking()
                 join v in _db.Set<Vehicle>().AsNoTracking()
                      on r.VehicleId equals v.Id
                 join b in _db.Set<Branch>().AsNoTracking()
                      on r.PickupBranchId equals b.Id
                 where r.UserId == userId
                 orderby r.CreatedAt descending
                 select new
                 {
                     r.Id,
                     r.VehicleId,
                     r.StartAt,
                     r.EndAt,
                     r.Days,
                     r.PriceTotal,
                     r.Status,
                     r.CreatedAt,
                     VehicleTitle = $"{v.Brand} {v.Model}",
                     v.Plate,
                     BranchName = b.Name,
                     City = b.City
                 })
                .ToListAsync();

            return reservations.Cast<dynamic>().ToList();
        }

        public async Task<dynamic> GetUserReservationByIdAsync(int userId, int reservationId)
        {
            var reservation = await
                (from r in _db.Set<Reservation>().AsNoTracking()
                 join v in _db.Set<Vehicle>().AsNoTracking()
                      on r.VehicleId equals v.Id
                 join b in _db.Set<Branch>().AsNoTracking()
                      on r.PickupBranchId equals b.Id
                 where r.UserId == userId && r.Id == reservationId
                 select new
                 {
                     r.Id,
                     r.VehicleId,
                     r.StartAt,
                     r.EndAt,
                     r.Days,
                     r.PriceTotal,
                     r.Status,
                     r.CreatedAt,
                     VehicleTitle = $"{v.Brand} {v.Model}",
                     v.Plate,
                     BranchName = b.Name,
                     City = b.City
                 })
                .FirstOrDefaultAsync();

            return reservation;
        }
    }
}
