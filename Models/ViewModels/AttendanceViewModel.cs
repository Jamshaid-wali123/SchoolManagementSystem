using System.ComponentModel.DataAnnotations;

namespace SchoolManagementSystem.Models.ViewModels
{
    public class AttendanceViewModel
    {
        [Required]
        public Guid SchoolId { get; set; }

        [Required]
        [Display(Name = "Class")]
        public Guid SchoolClassId { get; set; }

        [Display(Name = "Section")]
        public Guid? SchoolSectionId { get; set; }

        [Required]
        [DataType(DataType.Date)]
        [Display(Name = "Attendance Date")]
        public DateTime AttendanceDate { get; set; } = DateTime.Today;

        public List<StudentAttendanceItemViewModel> Students { get; set; }
            = new List<StudentAttendanceItemViewModel>();
    }

    public class StudentAttendanceItemViewModel
    {
        public Guid StudentId { get; set; }

        public string AdmissionNumber { get; set; } = string.Empty;

        public string StudentName { get; set; } = string.Empty;

        [Required]
        public string Status { get; set; } = "Present";

        public string? Remarks { get; set; }
    }
}