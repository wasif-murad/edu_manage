using System.ComponentModel.DataAnnotations;

namespace edu_manage.Models
{
    public class Company
    {
        public int CompanyId { get; set; }

        [Required(ErrorMessage = "Company/Institute Name is required.")]
        [MaxLength(150)]
        [Display(Name = "Institute Name")]
        public string CompanyName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Institute Email is required.")]
        [EmailAddress(ErrorMessage = "Invalid email format.")]
        [RegularExpression(@"^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$", ErrorMessage = "Please enter a valid email address.")]
        [MaxLength(150)]
        [Display(Name = "Official Email")]
        public string? Email { get; set; }

        [Required(ErrorMessage = "Institute Phone number is required.")]
        [RegularExpression(@"^(?:\+?8801|01)[3-9]\d{8}$", ErrorMessage = "Please enter a valid 11-digit Bangladeshi mobile number (e.g., 01712345678).")]
        [MaxLength(20)]
        [Display(Name = "Contact Phone")]
        public string? Phone { get; set; }

        [MaxLength(250)]
        public string? Address { get; set; }

        public bool IsActive { get; set; } = true;

        public ICollection<ApplicationUser> Users { get; set; }
            = new List<ApplicationUser>();
    }
}
