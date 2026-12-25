
using System.ComponentModel.DataAnnotations;

namespace SchoolManagementSystem.Models.ViewModels
{
    public class StaffEditViewModel
    {
        [Required]
        public Guid SchoolId { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        public string FullName { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Staff Role")]
        public string Role { get; set; } = string.Empty;
    }
}
