
namespace SchoolManagementSystem.Models.Entities
{
    public class School
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public string Name { get; set; } = string.Empty;

        public string Code { get; set; } = string.Empty;

        public string Slug { get; set; } = string.Empty;

        public string? Email { get; set; }

        public string? PhoneNumber { get; set; }

        public string? Address { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

        public ICollection<SchoolMembership> Memberships { get; set; }
            = new List<SchoolMembership>();

        public SchoolSetting? Settings { get; set; }
    }
}
