
using System.ComponentModel.DataAnnotations;

namespace SchoolManagementSystem.Models.ViewModels
{
    public class SchoolClassCreateViewModel
    {
        [Required]
        public Guid SchoolId { get; set; }

        [Required]
        [StringLength(100)]
        [Display(Name = "Class Name")]
        public string Name { get; set; } = string.Empty;

        [StringLength(300)]
        public string? Description { get; set; }
    }
}
