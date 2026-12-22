
using Microsoft.AspNetCore.Identity;
using SchoolManagementSystem.Models.Entities;

namespace SchoolManagementSystem.Models
{
    public class ApplicationUser : IdentityUser
    {
        public string FullName { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

        // A user can belong to multiple schools.
        public ICollection<SchoolMembership> SchoolMemberships { get; set; }
            = new List<SchoolMembership>();
    }
}
