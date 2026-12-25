
using System.ComponentModel.DataAnnotations;

namespace SchoolManagementSystem.Models.Entities
{
    public class StaffAttendance
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        [Required]
        public Guid SchoolId { get; set; }

        [Required]
        public string StaffUserId { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Date)]
        public DateTime AttendanceDate { get; set; } = DateTime.Today;

        [Required]
        [StringLength(20)]
        public string Status { get; set; } = "Present";

        [StringLength(300)]
        public string? Remarks { get; set; }

        [Required]
        public string MarkedByUserId { get; set; } = string.Empty;

        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

        // Navigation properties
        public School School { get; set; } = null!;

        public ApplicationUser StaffUser { get; set; } = null!;

        public ApplicationUser MarkedByUser { get; set; } = null!;
    }
}
