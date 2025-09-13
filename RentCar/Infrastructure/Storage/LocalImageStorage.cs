using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace RentCar.Infrastructure.Storage
{
    public interface IImageStorage
    {
        Task<string> SaveAsync(IFormFile file, string category = "vehicles");
        Task<bool> DeleteAsync(string relativePath);
    }

    public class LocalImageStorage : IImageStorage
    {
        private static readonly string[] AllowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp", ".gif" };
        private static readonly string[] AllowedContentTypes = new[] { "image/jpeg", "image/png", "image/webp", "image/gif" };

        private readonly string _webRootPath;

        public LocalImageStorage(IWebHostEnvironment env)
        {
            _webRootPath = env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
        }

        public async Task<string> SaveAsync(IFormFile file, string category = "vehicles")
        {
            if (file == null || file.Length == 0)
                throw new InvalidOperationException("Yüklenecek dosya boş.");

            if (!AllowedContentTypes.Contains(file.ContentType))
                throw new InvalidOperationException("Yalnızca resim dosyaları yükleyebilirsiniz (jpeg/png/webp/gif).");

            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!AllowedExtensions.Contains(ext))
                throw new InvalidOperationException($"İzin verilmeyen uzantı: {ext}");

            var folder = Path.Combine(_webRootPath, "uploads", category.Replace('\\', '/').Trim('/'));
            Directory.CreateDirectory(folder);

            var uniqueName = $"{Guid.NewGuid():N}{ext}";
            var fullPath = Path.Combine(folder, uniqueName);

            await using (var stream = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 8192, useAsync: true))
            {
                await file.CopyToAsync(stream);
            }

            // Uygulamada kullanılacak göreli yol
            var rel = $"/uploads/{category.Trim('/')}/{uniqueName}".Replace("\\", "/");
            return rel;
        }

        public Task<bool> DeleteAsync(string relativePath)
        {
            if (string.IsNullOrWhiteSpace(relativePath)) return Task.FromResult(false);
            var clean = relativePath.TrimStart('~').TrimStart('/');
            var full = Path.Combine(_webRootPath, clean.Replace("/", Path.DirectorySeparatorChar.ToString()));
            if (File.Exists(full))
            {
                File.Delete(full);
                return Task.FromResult(true);
            }
            return Task.FromResult(false);
        }
    }
}
