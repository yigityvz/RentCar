using Microsoft.AspNetCore.Http.Features;
using Microsoft.EntityFrameworkCore;
using RentCar.Infrastructure.Repositories.Admin;
using RentCar.Web;
using RentCar.Web.Data;
using RentCar.Web.Infrastructure.Database;
using RentCar.Web.Infrastructure.Payments;
using RentCar.Web.Infrastructure.Repositories;
using RentCar.Web.Services;
using RentCar.Hubs;
using System.Globalization;
using Microsoft.AspNetCore.Authentication.Cookies;

var builder = WebApplication.CreateBuilder(args);

// --- DbContext ---
var cs = builder.Configuration.GetConnectionString("RentCar");
builder.Services.AddDbContext<SchemaDbContext>(opt =>
    opt.UseMySql(cs, ServerVersion.AutoDetect(cs)));
builder.Services.AddScoped<DataSeeder>();

// --- MVC ---
builder.Services.AddControllersWithViews();

// --- DI: Data access ---
builder.Services.AddSingleton<IDbConnectionFactory, MySqlConnectionFactory>(); // tekil (config'e bağlı, stateful değil)
builder.Services.AddScoped<IVehicleReadRepository, VehicleReadRepository>();
builder.Services.AddScoped<IReservationWriteRepository, ReservationWriteRepository>();
builder.Services.AddScoped<IReservationReadRepository, ReservationReadRepository>();

// --- DI: Admin repo'ları ---
builder.Services.AddScoped<IBranchRepository, BranchRepository>();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(opt =>
    {
        opt.LoginPath = "/";            // giriş lazım olursa ana sayfaya döner (modal'ı açarsın)
        opt.LogoutPath = "/";           // çıkıştan sonra ana sayfa
        opt.AccessDeniedPath = "/";     // yetki yoksa ana sayfa
        opt.SlidingExpiration = true;
        opt.ExpireTimeSpan = TimeSpan.FromDays(7);
        opt.Cookie.Name = "rentcar.auth";
        opt.Cookie.HttpOnly = true;
        opt.Cookie.SameSite = SameSiteMode.Lax;
    });

builder.Services.AddAuthorization();
builder.Services.AddScoped<IReservationReadRepository, ReservationReadRepository>();

// --- SignalR ---
builder.Services.AddSignalR();

// --- Payments (Fake Payment System) ---
builder.Services.AddScoped<IPaymentService, FakePaymentService>(); // Fake ödeme sistemi (Iyzico'ya benzer)

// DİĞER DI kayıtları...
builder.Services.AddScoped<IAdminVehicleRepository, AdminVehicleRepository>();
builder.Services.Configure<FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 50_000_000; // 50 MB
});
builder.Services.AddStorageServices();

var culture = new CultureInfo("tr-TR");
CultureInfo.DefaultThreadCurrentCulture = culture;
CultureInfo.DefaultThreadCurrentUICulture = culture;

var app = builder.Build();

// Tüm localhost adreslerinde çalışacak şekilde ayarla
app.Urls.Clear();
app.Urls.Add("http://0.0.0.0:5000");
app.Urls.Add("https://0.0.0.0:5001");

using (var scope = app.Services.CreateScope())
{
    var seeder = scope.ServiceProvider.GetRequiredService<DataSeeder>();
    seeder.SeedAsync().GetAwaiter().GetResult();
}

// --- Pipeline ---
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseAuthentication();
app.UseAuthorization();

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();
// app.UseAuthentication(); // Identity ekleyince açarsın
app.UseAuthorization();

// Attribute routing kullanan controller'ın varsa kalsın; yoksa sorun değil:
app.MapControllers();

// --- SignalR Hub Mapping ---
app.MapHub<PaymentHub>("/paymentHub");

// --- Routes ---
// Areas: Admin -> Dashboard (default), Web -> Home (explicit kullanılıyor)
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// Root'u doğrudan Web/Home/Index'e yönlendir (URL'de görünmez)
app.MapControllerRoute(
    name: "root",
    pattern: "",
    defaults: new { area = "Web", controller = "Home", action = "Index" });

app.Run();
