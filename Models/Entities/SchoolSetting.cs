
namespace SchoolManagementSystem.Models.Entities
{
    public class SchoolSetting
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public Guid SchoolId { get; set; }

        public string Currency { get; set; } = "PKR";

        public string TimeZone { get; set; } = "Asia/Karachi";

        public string AcademicYear { get; set; } = string.Empty;

        public string? LogoPath { get; set; }

        public string? Website { get; set; }

        public string? LogoUrl { get; set; }

        public string? PrimaryColor { get; set; }

        public string? SecondaryColor { get; set; }

        public DateTime CreatedAtUtc { get; set; }
            = DateTime.UtcNow;

        public DateTime UpdatedAtUtc { get; set; }
            = DateTime.UtcNow;

        public School School { get; set; } = null!;
    }
}
