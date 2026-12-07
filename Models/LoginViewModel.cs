using System.ComponentModel.DataAnnotations;

namespace edu_manage.Models
{
    public class LoginViewModel
    {
        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Invalid Email Address")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password is required")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        public bool RememberMe { get; set; }

        // User portal accepts Student and Teacher roles; Admin and Manager are exact matches.
        public string PortalRole { get; set; } = "User";

        public string? ReturnUrl { get; set; }
    }
}
