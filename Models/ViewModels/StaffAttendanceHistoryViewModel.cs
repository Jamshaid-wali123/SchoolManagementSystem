
using System.ComponentModel.DataAnnotations;

namespace SchoolManagementSystem.Models.ViewModels
{
    public class StaffAttendanceHistoryViewModel
    {
        public Guid SchoolId { get; set; }

        public string SchoolName { get; set; } = string.Empty;

        [DataType(DataType.Date)]
        public DateTime? FromDate { get; set; }

        [DataType(DataType.Date)]
        public DateTime? ToDate { get; set; }

        public int TotalRecords { get; set; }

        public int PresentCount { get; set; }

        public int AbsentCount { get; set; }

        public int LateCount { get; set; }

        public int HalfDayCount { get; set; }

        public List<StaffAttendanceHistoryRowViewModel> Records { get; set; } = new();
    }

    public class StaffAttendanceHistoryRowViewModel
    {
        public string StaffName { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public DateTime AttendanceDate { get; set; }

        public string Status { get; set; } = string.Empty;

        public string? Remarks { get; set; }
    }
}
