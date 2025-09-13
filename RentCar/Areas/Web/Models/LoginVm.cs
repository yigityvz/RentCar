using System.ComponentModel.DataAnnotations;

namespace RentCar.Areas.Web.Models
{
    public class LoginVm
    {
        [Required, StringLength(50)]
        public string Username { get; set; } = null!;

        [Required, StringLength(100, MinimumLength = 4)]
        public string Password { get; set; } = null!;

        public bool IsAdmin { get; set; }
    }
}
