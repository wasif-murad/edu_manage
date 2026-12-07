using Microsoft.AspNetCore.Identity;

namespace edu_manage.Models
{
    public class ApplicationRole : IdentityRole
    {
        public string? Description { get; set; }
    }
}
