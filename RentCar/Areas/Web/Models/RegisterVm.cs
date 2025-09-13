using System.ComponentModel.DataAnnotations;

namespace RentCar.Areas.Web.Models
{
    public class RegisterVm
    {
        [Required, StringLength(50)]
        public string FirstName { get; set; } = null!;

        [Required, StringLength(50)]
        public string LastName { get; set; } = null!;

        [Required, StringLength(100)]
        [EmailAddress]
        public string Email { get; set; } = null!;

        [Required, StringLength(50)]
        public string Username { get; set; } = null!;

        [Required, StringLength(100, MinimumLength = 4)]
        public string Password { get; set; } = null!;
    }
}
