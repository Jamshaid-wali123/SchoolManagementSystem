
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SchoolManagementSystem.Data;
using SchoolManagementSystem.Models;
using SchoolManagementSystem.Models.ViewModels;

namespace SchoolManagementSystem.Controllers
{
    [Authorize]
    public class SchoolPortalController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public SchoolPortalController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null || !user.IsActive)
            {
                return Forbid();
            }

            var memberships = await _context.SchoolMemberships
                .AsNoTracking()
                .Include(m => m.School)
                .Where(m =>
                    m.UserId == user.Id &&
                    m.IsActive &&
                    m.School.IsActive)
                .OrderBy(m => m.School.Name)
                .ToListAsync();

            var model = new SchoolSelectionViewModel
            {
                Memberships = memberships
            };

            return View(model);
        }

        public async Task<IActionResult> Dashboard(Guid schoolId)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null || !user.IsActive)
            {
                return Forbid();
            }

            var membership = await _context.SchoolMemberships
                .AsNoTracking()
                .Include(m => m.School)
                .FirstOrDefaultAsync(m =>
                    m.SchoolId == schoolId &&
                    m.UserId == user.Id &&
                    m.IsActive &&
                    m.School.IsActive);

            if (membership == null)
            {
                return Forbid();
            }

            string role = membership.Role;

            var managementRoles = new[]
            {
                "SchoolOwner",
                "Principal"
            };

            var leadershipRoles = new[]
            {
                "SchoolOwner",
                "Principal",
                "VicePrincipal"
            };

            var model = new SchoolDashboardViewModel
            {
                SchoolId = membership.SchoolId,
                SchoolName = membership.School.Name,
                SchoolCode = membership.School.Code,
                UserRole = role,

                CanManageStudents =
                    leadershipRoles.Contains(role) ||
                    role == "AdmissionOfficer",

                CanManageStaff =
                    leadershipRoles.Contains(role),

                CanManageFees =
                    managementRoles.Contains(role) ||
                    role == "Accountant",

                CanManageAttendance =
                    leadershipRoles.Contains(role) ||
                    role == "Teacher" ||
                    role == "ClassTeacher",

                CanManageAdmissions =
                    leadershipRoles.Contains(role) ||
                    role == "AdmissionOfficer" ||
                    role == "Receptionist",

                CanManageLibrary =
                    managementRoles.Contains(role) ||
                    role == "Librarian" ||
                    role == "Teacher" ||
                    role == "Student",

                CanManageTransport =
                    managementRoles.Contains(role) ||
                    role == "TransportManager"
            };

            return View(model);
        }
    }
}
