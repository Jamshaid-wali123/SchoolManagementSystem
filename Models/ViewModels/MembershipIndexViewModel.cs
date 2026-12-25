
using SchoolManagementSystem.Models.Entities;

namespace SchoolManagementSystem.Models.ViewModels
{
    public class MembershipIndexViewModel
    {
        public Guid? SelectedSchoolId { get; set; }

        public List<School> Schools { get; set; } = new();

        public List<SchoolMembership> Memberships { get; set; } = new();

        public int TotalMembers { get; set; }

        public int ActiveMembers { get; set; }

        public int InactiveMembers { get; set; }
    }
}
