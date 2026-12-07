using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace edu_manage.Models
{
    public class AppointManagerViewModel
    {
        [Required(ErrorMessage = "Manager Gmail / Email address is required.")]
        [EmailAddress(ErrorMessage = "Please enter a valid email format.")]
        [RegularExpression(@"^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$", ErrorMessage = "Please enter a valid email address (e.g. manager@gmail.com).")]
        [Display(Name = "Manager Gmail / Email Address")]
        public string Email { get; set; } = string.Empty;

        [Display(Name = "Full Name (Optional for existing registered user)")]
        [StringLength(100, ErrorMessage = "Name must be at least 3 characters.", MinimumLength = 3)]
        public string? FullName { get; set; }

        [Display(Name = "Assigned Coaching Branch / Institute")]
        [Required(ErrorMessage = "Please select a branch / institute for this manager.")]
        public int CompanyId { get; set; }

        [Display(Name = "Temporary Password (Optional, defaults to Manager@123)")]
        [StringLength(100, ErrorMessage = "Password must be at least 4 characters.", MinimumLength = 4)]
        [DataType(DataType.Password)]
        public string? TemporaryPassword { get; set; } = "Manager@123";

        [Display(Name = "Contact Phone Number (Optional)")]
        public string? PhoneNumber { get; set; }

        // List of current managers to display on page
        public List<UserDisplayItem> CurrentManagers { get; set; } = new();
    }
}
