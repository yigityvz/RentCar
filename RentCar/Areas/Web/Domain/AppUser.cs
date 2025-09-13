using System;
using System.ComponentModel.DataAnnotations;

namespace RentCar.Web.Domain
{
    public class AppUser
    {
        public int Id { get; set; }

        [Required, StringLength(50)]
        public string Username { get; set; } = null!;

        [Required, StringLength(50)]
        public string FirstName { get; set; } = null!;

        [Required, StringLength(50)]
        public string LastName { get; set; } = null!;

        [Required, StringLength(100)]
        public string Email { get; set; } = null!;

        // PasswordHasher ile üretilmiş hash saklanır
        [Required, StringLength(255)]
        public string PasswordHash { get; set; } = null!;

        // true: admin, false: müşteri
        public bool IsAdmin { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
