
using System.ComponentModel.DataAnnotations;

namespace SchoolManagementSystem.Models.Entities
{
    public class Student
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        [Required]
        public Guid SchoolId { get; set; }

        [Required, MaxLength(50)]
        public string AdmissionNumber { get; set; } = string.Empty;

        [Required, MaxLength(150)]
        public string FullName { get; set; } = string.Empty;

        [MaxLength(20)]
        public string? Gender { get; set; }

        public DateTime? DateOfBirth { get; set; }

        [MaxLength(150)]
        public string? GuardianName { get; set; }

        [MaxLength(20)]
        public string? GuardianPhone { get; set; }

        [MaxLength(300)]
        public string? Address { get; set; }

        public DateTime AdmissionDate { get; set; } = DateTime.UtcNow;

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

        // School relationship
        public School School { get; set; } = null!;

        // Class assignment (optional)
        public Guid? SchoolClassId { get; set; }
        public SchoolClass? SchoolClass { get; set; }

        // Section assignment (optional)
        public Guid? SchoolSectionId { get; set; }
        public SchoolSection? SchoolSection { get; set; }
    }
}
