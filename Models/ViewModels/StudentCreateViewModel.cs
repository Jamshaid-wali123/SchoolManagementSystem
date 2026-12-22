
using System.ComponentModel.DataAnnotations;

namespace SchoolManagementSystem.Models.ViewModels
{
    public class StudentCreateViewModel
    {
        [Required]
        public Guid SchoolId { get; set; }

        [Required]
        [StringLength(50)]
        [Display(Name = "Admission Number")]
        public string AdmissionNumber { get; set; } = string.Empty;

        [Required]
        [StringLength(150)]
        [Display(Name = "Student Name")]
        public string FullName { get; set; } = string.Empty;

        [StringLength(20)]
        public string? Gender { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Date of Birth")]
        public DateTime? DateOfBirth { get; set; }

        [StringLength(150)]
        [Display(Name = "Parent / Guardian Name")]
        public string? GuardianName { get; set; }

        [Phone]
        [StringLength(20)]
        [Display(Name = "Guardian Phone")]
        public string? GuardianPhone { get; set; }

        [StringLength(300)]
        public string? Address { get; set; }

        [Required]
        [DataType(DataType.Date)]
        [Display(Name = "Admission Date")]
        public DateTime AdmissionDate { get; set; } = DateTime.Today;

        // Class and Section assignment
        [Display(Name = "Class")]
        public Guid? SchoolClassId { get; set; }

        [Display(Name = "Section")]
        public Guid? SchoolSectionId { get; set; }
    }
}
