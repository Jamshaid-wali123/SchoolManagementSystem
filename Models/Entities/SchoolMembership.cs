
using SchoolManagementSystem.Models;

namespace SchoolManagementSystem.Models.Entities
{
    public class SchoolMembership
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public Guid SchoolId { get; set; }

        public string UserId { get; set; } = string.Empty;

        public string Role { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;

        public DateTime JoinedAtUtc { get; set; } = DateTime.UtcNow;

        public School School { get; set; } = null!;

        public ApplicationUser User { get; set; } = null!;
    }
}
