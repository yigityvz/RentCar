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
    public class BranchesController : Controller
    {
        private readonly SchemaDbContext _context;
        
        public BranchesController(SchemaDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var branches = await _context.Branches.ToListAsync();
            ViewData["Title"] = "Şubeler";
            return View(branches);
        }

        public IActionResult Create()
        {
            ViewData["Title"] = "Yeni Şube";
            return View(new Branch());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Branch branch)
        {
            if (!ModelState.IsValid) 
                return View(branch);
                
            try
            {
                _context.Branches.Add(branch);
                await _context.SaveChangesAsync();
                TempData["success"] = "Şube başarıyla eklendi.";
                return RedirectToAction(nameof(Index));
            }
            catch
            {
                ModelState.AddModelError("", "Şube eklenirken bir hata oluştu.");
                return View(branch);
            }
        }

        public async Task<IActionResult> Edit(int id)
        {
            var branch = await _context.Branches.FindAsync(id);
            if (branch == null) 
                return NotFound();
                
            ViewData["Title"] = $"Şube Düzenle - {branch.Name}";
            return View(branch);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Branch branch)
        {
            if (!ModelState.IsValid) 
                return View(branch);
                
            try
            {
                _context.Branches.Update(branch);
                await _context.SaveChangesAsync();
                TempData["success"] = "Şube başarıyla güncellendi.";
                return RedirectToAction(nameof(Index));
            }
            catch
            {
                ModelState.AddModelError("", "Şube güncellenirken bir hata oluştu.");
                return View(branch);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var branch = await _context.Branches.FindAsync(id);
            if (branch == null) 
                return NotFound();
                
            try
            {
                _context.Branches.Remove(branch);
                await _context.SaveChangesAsync();
                TempData["success"] = "Şube başarıyla silindi.";
            }
            catch
            {
                TempData["error"] = "Şube silinirken bir hata oluştu.";
            }
            
            return RedirectToAction(nameof(Index));
        }
    }
}
