
using System.ComponentModel.DataAnnotations;

namespace SchoolManagementSystem.Models.Entities
{
    public class SchoolSection
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        [Required]
        public Guid SchoolClassId { get; set; }

        [Required]
        [MaxLength(50)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(300)]
        public string? Description { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

        public SchoolClass SchoolClass { get; set; } = null!;
    }
}
