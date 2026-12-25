
using SchoolManagementSystem.Models;

namespace SchoolManagementSystem.Models.ViewModels
{
    public class StaffIndexViewModel
    {
        public Guid SchoolId { get; set; }

        public string SchoolName { get; set; } = string.Empty;

        public List<StaffMemberViewModel> StaffMembers { get; set; } = new();

        public int TotalStaff { get; set; }

        public int ActiveStaff { get; set; }

        public int InactiveStaff { get; set; }
    }

    public class StaffMemberViewModel
    {
        public string UserId { get; set; } = string.Empty;

        public string FullName { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public string Role { get; set; } = string.Empty;

        public bool IsActive { get; set; }

        public DateTime JoinedAtUtc { get; set; }
    }
}
