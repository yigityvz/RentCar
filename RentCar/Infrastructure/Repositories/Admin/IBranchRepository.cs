using System.Collections.Generic;
using System.Threading.Tasks;
using RentCar.Areas.Admin.Models;

namespace RentCar.Infrastructure.Repositories.Admin
{
    public interface IBranchRepository
    {
        Task<IEnumerable<BranchVm>> GetAllAsync();
        Task<BranchVm?> GetAsync(int id);
        Task<int> CreateAsync(BranchVm vm);
        Task UpdateAsync(BranchVm vm);
        Task DeleteAsync(int id);
    }
}
