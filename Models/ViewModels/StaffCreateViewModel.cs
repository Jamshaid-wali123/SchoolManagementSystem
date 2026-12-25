
using System.ComponentModel.DataAnnotations;

namespace SchoolManagementSystem.Models.ViewModels
{
    public class StaffCreateViewModel
    {
        [Required]
        public Guid SchoolId { get; set; }

        [Required]
        [EmailAddress]
        [Display(Name = "Staff Email")]
        public string UserEmail { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Staff Role")]
        public string Role { get; set; } = string.Empty;
    }
}
