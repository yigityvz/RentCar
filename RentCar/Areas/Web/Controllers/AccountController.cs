using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RentCar.Areas.Web.Models;
using RentCar.Web.Data;
using RentCar.Web.Domain;
using System.Security.Claims;

namespace RentCar.Areas.Web.Controllers
{
    [Area("Web")]
    public class AccountController : Controller
    {
        private readonly SchemaDbContext _db;
        private readonly PasswordHasher<AppUser> _hasher = new();

        public AccountController(SchemaDbContext db) => _db = db;

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterVm vm)
        {
            if (!ModelState.IsValid)
            {
                TempData["error"] = "Formu kontrol edin.";
                return RedirectToAction("Index", "Home", new { area = "Web" });
            }

            var uname = vm.Username.Trim();
            if (await _db.AppUsers.AnyAsync(u => u.Username == uname))
            {
                TempData["error"] = "Bu kullanıcı adı zaten kullanılıyor.";
                return RedirectToAction("Index", "Home", new { area = "Web" });
            }

            var user = new AppUser 
            { 
                Username = uname,
                FirstName = vm.FirstName?.Trim(),
                LastName = vm.LastName?.Trim(), 
                Email = vm.Email?.Trim(), 
                IsAdmin = false 
            };
            user.PasswordHash = _hasher.HashPassword(user, vm.Password);

            _db.AppUsers.Add(user);
            await _db.SaveChangesAsync();

            TempData["success"] = "Kayıt başarılı. Giriş yapabilirsiniz.";
            return RedirectToAction("Index", "Home", new { area = "Web" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginVm vm)
        {
            if (!ModelState.IsValid)
            {
                TempData["error"] = "Formu kontrol edin.";
                return RedirectToAction("Index", "Home", new { area = "Web" });
            }

            var uname = vm.Username.Trim();
            var user = await _db.AppUsers.SingleOrDefaultAsync(u => u.Username == uname);
            if (user is null)
            {
                TempData["error"] = "Kullanıcı bulunamadı.";
                return RedirectToAction("Index", "Home", new { area = "Web" });
            }

            var vr = _hasher.VerifyHashedPassword(user, user.PasswordHash, vm.Password);
            if (vr == PasswordVerificationResult.Failed)
            {
                TempData["error"] = "Şifre hatalı.";
                return RedirectToAction("Index", "Home", new { area = "Web" });
            }

            // Claims
            var role = user.IsAdmin ? "Admin" : "Customer";
            var claims = new List<Claim>
    {
        new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
        new Claim(ClaimTypes.Name, user.Username),
        new Claim(ClaimTypes.Role, role)
    };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);

            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);

            // Rol uyum kontrolü + yönlendirme
            if (vm.IsAdmin && user.IsAdmin)
                return RedirectToAction("Index", "Home", new { area = "Admin" });

            if (!vm.IsAdmin && !user.IsAdmin)
                return RedirectToAction("Index", "Home", new { area = "Web" });

            TempData["error"] = "Rol seçimi geçersiz.";
            return RedirectToAction("Index", "Home", new { area = "Web" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            TempData["success"] = "Çıkış yapıldı.";
            return RedirectToAction("Index", "Home", new { area = "Web" });
        }
    }
}
