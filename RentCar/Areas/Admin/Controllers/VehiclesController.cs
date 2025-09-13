using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RentCar.Areas.Admin.Models;
using RentCar.Infrastructure.Repositories.Admin; // kendi repo namespace’in
using RentCar.Infrastructure.Storage;

namespace RentCar.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class VehiclesController : Controller
    {
        private readonly IAdminVehicleRepository _repo;
        private readonly IWebHostEnvironment _env;
        private readonly IImageStorage _imageStorage;
        public VehiclesController(IAdminVehicleRepository repo, IWebHostEnvironment env, IImageStorage imageStorage)
        {
            _repo = repo;
            _env = env;
            _imageStorage = imageStorage;
        }

        // /Admin/Vehicles
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var list = await _repo.GetListAsync(); // Brand, Model, Plate, City, IsActive vb. dönen dto
            return View(list);
        }

        // /Admin/Vehicles/Create
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            // şube dropdown için
            ViewBag.Branches = await _repo.GetBranchesSelectListAsync();
            return View(new VehicleEditVm());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(VehicleEditVm vm, IFormFile? mainPhoto, IFormFileCollection? additionalPhotos)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Branches = await _repo.GetBranchesSelectListAsync();
                return View(vm);
            }

            var id = await _repo.CreateAsync(vm);
            
            // Ana fotoğraf yükleme
            if (mainPhoto != null && mainPhoto.Length > 0)
            {
                await UploadVehicleImage(id, mainPhoto, true);
            }
            
            // Ek fotoğraflar yükleme
            if (additionalPhotos != null && additionalPhotos.Count > 0)
            {
                foreach (var photo in additionalPhotos)
                {
                    if (photo.Length > 0)
                    {
                        await UploadVehicleImage(id, photo, false);
                    }
                }
            }
            
            TempData["success"] = "Araç ve fotoğraflar başarıyla eklendi.";
            return RedirectToAction(nameof(Index));
        }

        // /Admin/Vehicles/Edit/5
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var vm = await _repo.GetAsync(id);
            if (vm is null) return NotFound();

            ViewBag.Branches = await _repo.GetBranchesSelectListAsync();
            ViewBag.Images = await _repo.GetImagesAsync(id);
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(VehicleEditVm vm)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Branches = await _repo.GetBranchesSelectListAsync();
                return View(vm);
            }

            await _repo.UpdateAsync(vm);
            TempData["success"] = "Araç güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        // /Admin/Vehicles/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            await _repo.DeleteAsync(id);
            TempData["success"] = "Araç silindi.";
            return RedirectToAction(nameof(Index));
        }

        private async Task UploadVehicleImage(int vehicleId, IFormFile file, bool isCover)
        {
            if (file == null || file.Length == 0)
            {
                return;
            }

            // Dosya boyutu kontrolü (25MB)
            if (file.Length > 25 * 1024 * 1024)
            {
                return;
            }

            // Dosya tipi kontrolü
            var allowedTypes = new[] { "image/jpeg", "image/png", "image/webp", "image/gif" };
            if (!allowedTypes.Contains(file.ContentType.ToLower()))
            {
                return;
            }

            try
            {
                // Benzersiz dosya adı oluştur
                var fileName = $"{Guid.NewGuid()}{Path.GetExtension(file.FileName)}";
                var uploadPath = Path.Combine("wwwroot", "uploads", "vehicles", vehicleId.ToString());
                
                // Klasör yoksa oluştur
                if (!Directory.Exists(uploadPath))
                {
                    Directory.CreateDirectory(uploadPath);
                }

                var fullPath = Path.Combine(uploadPath, fileName);
                
                // Dosyayı kaydet
                using (var stream = new FileStream(fullPath, FileMode.Create))
                {
                    await file.CopyToAsync(stream);
                }

                // Veritabanına kaydet
                var imagePath = $"/uploads/vehicles/{vehicleId}/{fileName}";
                await _repo.AddImageAsync(vehicleId, imagePath, isCover);
            }
            catch (Exception ex)
            {
                // Hata loglanabilir ama işlem durdurulmaz
                Console.WriteLine($"Fotoğraf yükleme hatası: {ex.Message}");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UploadImage(int id, IFormFile file, bool isCover)
        {
            if (file == null || file.Length == 0)
            {
                TempData["error"] = "Lütfen bir dosya seçin.";
                return RedirectToAction("Edit", new { id });
            }

            // Dosya boyutu kontrolü (25MB)
            if (file.Length > 25 * 1024 * 1024)
            {
                TempData["error"] = "Dosya boyutu 25MB'dan küçük olmalıdır.";
                return RedirectToAction("Edit", new { id });
            }

            // Dosya tipi kontrolü
            var allowedTypes = new[] { "image/jpeg", "image/png", "image/webp", "image/gif" };
            if (!allowedTypes.Contains(file.ContentType.ToLower()))
            {
                TempData["error"] = "Sadece resim dosyaları yükleyebilirsiniz.";
                return RedirectToAction("Edit", new { id });
            }

            try
            {
                // Benzersiz dosya adı oluştur
                var fileName = $"{Guid.NewGuid()}{Path.GetExtension(file.FileName)}";
                var uploadPath = Path.Combine("wwwroot", "uploads", "vehicles", id.ToString());
                
                // Klasör yoksa oluştur
                if (!Directory.Exists(uploadPath))
                {
                    Directory.CreateDirectory(uploadPath);
                }

                var fullPath = Path.Combine(uploadPath, fileName);
                
                // Dosyayı kaydet
                using (var stream = new FileStream(fullPath, FileMode.Create))
                {
                    await file.CopyToAsync(stream);
                }

                // Veritabanına kaydet
                var imagePath = $"/uploads/vehicles/{id}/{fileName}";
                await _repo.AddImageAsync(id, imagePath, isCover);
                
                TempData["success"] = "Görsel başarıyla yüklendi.";
            }
            catch (Exception ex)
            {
                TempData["error"] = $"Yükleme hatası: {ex.Message}";
            }

            return RedirectToAction("Edit", new { id });
        }



        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MakeCover(int vehicleId, int imageId)
        {
            await _repo.MakeImageCoverAsync(vehicleId, imageId);
            TempData["success"] = "Kapak güncellendi.";
            return RedirectToAction(nameof(Edit), new { id = vehicleId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteImage(int vehicleId, int imageId, string path)
        {
            try
            {
                // Önce DB kaydını temizle
                await _repo.DeleteImageAsync(imageId);

                // Sonra fiziksel dosyayı sil (varsa)
                if (!string.IsNullOrEmpty(path) && path.StartsWith("/uploads/"))
                {
                    var fullPath = Path.Combine("wwwroot", path.TrimStart('/'));
                    if (System.IO.File.Exists(fullPath))
                    {
                        System.IO.File.Delete(fullPath);
                    }
                }

                TempData["success"] = "Görsel başarıyla silindi.";
            }
            catch (Exception ex)
            {
                TempData["error"] = $"Görsel silinirken hata: {ex.Message}";
            }

            return RedirectToAction(nameof(Edit), new { id = vehicleId });
        }
    }


}

