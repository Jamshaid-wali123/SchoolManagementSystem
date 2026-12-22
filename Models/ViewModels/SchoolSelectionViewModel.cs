
using SchoolManagementSystem.Models.Entities;

namespace SchoolManagementSystem.Models.ViewModels
{
    public class SchoolSelectionViewModel
    {
        public List<SchoolMembership> Memberships { get; set; }
            = new List<SchoolMembership>();
    }
}
