
using System.ComponentModel.DataAnnotations;

namespace SchoolManagementSystem.Models.ViewModels
{
    public class StaffAttendanceViewModel
    {
        public Guid SchoolId { get; set; }

        public string SchoolName { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Date)]
        public DateTime AttendanceDate { get; set; } = DateTime.Today;

        public List<StaffAttendanceRowViewModel> StaffMembers { get; set; } = new();
    }

    public class StaffAttendanceRowViewModel
    {
        public string UserId { get; set; } = string.Empty;

        public string FullName { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public string Status { get; set; } = "Present";

        public string? Remarks { get; set; }
    }
}
