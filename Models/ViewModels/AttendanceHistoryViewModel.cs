using System.ComponentModel.DataAnnotations;

namespace SchoolManagementSystem.Models.ViewModels
{
    public class AttendanceHistoryViewModel
    {
        public Guid SchoolId { get; set; }

        [Display(Name = "Class")]
        public Guid? SchoolClassId { get; set; }

        [Display(Name = "Section")]
        public Guid? SchoolSectionId { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "From Date")]
        public DateTime? FromDate { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "To Date")]
        public DateTime? ToDate { get; set; }

        public string SchoolName { get; set; } = string.Empty;

        public int TotalRecords { get; set; }

        public int PresentCount { get; set; }

        public int AbsentCount { get; set; }

        public int LateCount { get; set; }

        public int LeaveCount { get; set; }

        public List<AttendanceHistoryItemViewModel> Records { get; set; }
            = new List<AttendanceHistoryItemViewModel>();
    }

    public class AttendanceHistoryItemViewModel
    {
        public Guid AttendanceId { get; set; }

        public string AdmissionNumber { get; set; } = string.Empty;

        public string StudentName { get; set; } = string.Empty;

        public string ClassName { get; set; } = string.Empty;

        public string SectionName { get; set; } = string.Empty;

        public DateTime AttendanceDate { get; set; }

        public string Status { get; set; } = string.Empty;

        public string? Remarks { get; set; }
    }
}