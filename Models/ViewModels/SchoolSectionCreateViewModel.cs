
using System.ComponentModel.DataAnnotations;

namespace SchoolManagementSystem.Models.ViewModels
{
    public class SchoolSectionCreateViewModel
    {
        [Required]
        public Guid SchoolClassId { get; set; }

        [Required]
        [StringLength(50)]
        [Display(Name = "Section Name")]
        public string Name { get; set; } = string.Empty;

        [StringLength(300)]
        public string? Description { get; set; }
    }
}
