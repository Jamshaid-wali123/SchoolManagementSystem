
using System.ComponentModel.DataAnnotations;

namespace SchoolManagementSystem.Models.ViewModels
{
    public class StaffMonthlyAttendanceReportViewModel
    {
        public Guid SchoolId { get; set; }

        public string SchoolName { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Date)]
        public DateTime SelectedMonth { get; set; } = DateTime.Today;

        public int TotalStaff { get; set; }

        public int TotalPresent { get; set; }

        public int TotalAbsent { get; set; }

        public int TotalLate { get; set; }

        public int TotalHalfDay { get; set; }

        public List<StaffMonthlyAttendanceRowViewModel> StaffMembers
        { get; set; } = new();
    }

    public class StaffMonthlyAttendanceRowViewModel
    {
        public string UserId { get; set; } = string.Empty;

        public string StaffName { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public int TotalDays { get; set; }

        public int PresentDays { get; set; }

        public int AbsentDays { get; set; }

        public int LateDays { get; set; }

        public int HalfDays { get; set; }
    }
}
