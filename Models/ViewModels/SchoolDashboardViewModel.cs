
namespace SchoolManagementSystem.Models.ViewModels
{
    public class SchoolDashboardViewModel
    {
        public Guid SchoolId { get; set; }

        public string SchoolName { get; set; } = string.Empty;

        public string SchoolCode { get; set; } = string.Empty;

        public string UserRole { get; set; } = string.Empty;

        public bool CanManageStudents { get; set; }

        public bool CanManageStaff { get; set; }

        public bool CanManageFees { get; set; }

        public bool CanManageAttendance { get; set; }

        public bool CanManageAdmissions { get; set; }

        public bool CanManageLibrary { get; set; }

        public bool CanManageTransport { get; set; }
    }
}
