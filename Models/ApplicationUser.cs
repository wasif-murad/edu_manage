using Microsoft.AspNetCore.Identity;

namespace edu_manage.Models
{
    public class ApplicationUser : IdentityUser
    {
        public string FullName { get; set; } = string.Empty;

        public int? CompanyId { get; set; }

        public Company? Company { get; set; }
    }
}
