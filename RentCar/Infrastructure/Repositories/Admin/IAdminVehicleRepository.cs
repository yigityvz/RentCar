using Microsoft.AspNetCore.Mvc.Rendering;
using RentCar.Areas.Admin.Models;

namespace RentCar.Infrastructure.Repositories.Admin
{
    public interface IAdminVehicleRepository
    {
        Task<IEnumerable<VehicleListItemAdminVm>> GetListAsync();
        Task<VehicleEditVm?> GetAsync(int id);
        Task<int> CreateAsync(VehicleEditVm vm);
        Task UpdateAsync(VehicleEditVm vm);
        Task DeleteAsync(int id);

        Task<IEnumerable<SelectListItem>> GetBranchesSelectListAsync();

        // Görseller
        Task<IEnumerable<VehicleImageAdminVm>> GetImagesAsync(int vehicleId);
        Task AddImageAsync(int vehicleId, string pathOrUrl, bool isCover);
        Task MakeImageCoverAsync(int vehicleId, int imageId);
        Task DeleteImageAsync(int imageId);                 // tek parametreli silme
        Task RemoveImageAsync(int imageId, int vehicleId);  // istersen bunu da koru
    }
}
