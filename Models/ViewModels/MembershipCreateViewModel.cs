
using System.ComponentModel.DataAnnotations;

namespace SchoolManagementSystem.Models.ViewModels
{
    public class MembershipCreateViewModel
    {
        [Required]
        public Guid SchoolId { get; set; }

        [Required]
        [EmailAddress]
        [Display(Name = "User Email")]
        public string UserEmail { get; set; } = string.Empty;

        [Required]
        [Display(Name = "School Role")]
        public string Role { get; set; } = string.Empty;
    }
}
