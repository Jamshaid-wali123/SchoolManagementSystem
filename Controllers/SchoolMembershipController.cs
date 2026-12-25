
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SchoolManagementSystem.Authorization;
using SchoolManagementSystem.Data;
using SchoolManagementSystem.Models;
using SchoolManagementSystem.Models.Entities;
using SchoolManagementSystem.Models.ViewModels;

namespace SchoolManagementSystem.Controllers
{
    [Authorize(Roles = RoleConstants.SuperAdmin)]
    public class SchoolMembershipController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        private static readonly string[] SchoolRoles =
        {
            RoleConstants.SchoolOwner,
            RoleConstants.Principal,
            RoleConstants.VicePrincipal,
            RoleConstants.Accountant,
            RoleConstants.AdmissionOfficer,
            RoleConstants.Teacher,
            RoleConstants.ClassTeacher,
            RoleConstants.Librarian,
            RoleConstants.TransportManager,
            RoleConstants.Student,
            RoleConstants.Parent,
            RoleConstants.Receptionist
        };

        public SchoolMembershipController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // Display school memberships and summary.
        [HttpGet]
        public async Task<IActionResult> Index(Guid? schoolId)
        {
            var schools = await _context.Schools
                .AsNoTracking()
                .OrderBy(s => s.Name)
                .ToListAsync();

            var model = new MembershipIndexViewModel
            {
                Schools = schools,
                SelectedSchoolId = schoolId
            };

            if (schoolId.HasValue)
            {
                var memberships = await _context.SchoolMemberships
                    .AsNoTracking()
                    .Include(m => m.User)
                    .Include(m => m.School)
                    .Where(m => m.SchoolId == schoolId.Value)
                    .OrderBy(m => m.User.FullName)
                    .ToListAsync();

                model.Memberships = memberships;

                model.TotalMembers = memberships.Count;

                model.ActiveMembers =
                    memberships.Count(m => m.IsActive);

                model.InactiveMembers =
                    memberships.Count(m => !m.IsActive);
            }

            return View(model);
        }

        // Display membership creation form.
        [HttpGet]
        public async Task<IActionResult> Create(Guid? schoolId)
        {
            await LoadSchoolsAsync();

            var model = new MembershipCreateViewModel();

            if (schoolId.HasValue)
            {
                model.SchoolId = schoolId.Value;
            }

            return View(model);
        }

        // Add an existing registered user to a school.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            MembershipCreateViewModel model)
        {
            await LoadSchoolsAsync();

            if (!SchoolRoles.Contains(model.Role))
            {
                ModelState.AddModelError(
                    nameof(model.Role),
                    "Please select a valid school role.");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var school = await _context.Schools
                .FirstOrDefaultAsync(s => s.Id == model.SchoolId);

            if (school == null)
            {
                ModelState.AddModelError(
                    nameof(model.SchoolId),
                    "Selected school was not found.");

                return View(model);
            }

            if (!school.IsActive)
            {
                ModelState.AddModelError(
                    nameof(model.SchoolId),
                    "You cannot add members to an inactive school.");

                return View(model);
            }

            var user = await _userManager.FindByEmailAsync(
                model.UserEmail.Trim());

            if (user == null)
            {
                ModelState.AddModelError(
                    nameof(model.UserEmail),
                    "No registered user was found with this email.");

                return View(model);
            }

            if (!user.IsActive)
            {
                ModelState.AddModelError(
                    nameof(model.UserEmail),
                    "This user account is inactive.");

                return View(model);
            }

            // Verify selected Identity role.
            var hasIdentityRole = await _userManager.IsInRoleAsync(
                user,
                model.Role);

            if (!hasIdentityRole)
            {
                ModelState.AddModelError(
                    nameof(model.Role),
                    $"This user does not have the {model.Role} Identity role.");

                return View(model);
            }

            // Prevent duplicate membership.
            var alreadyMember = await _context.SchoolMemberships
                .AnyAsync(m =>
                    m.SchoolId == model.SchoolId &&
                    m.UserId == user.Id);

            if (alreadyMember)
            {
                ModelState.AddModelError(
                    nameof(model.UserEmail),
                    "This user is already a member of this school.");

                return View(model);
            }

            var membership = new SchoolMembership
            {
                Id = Guid.NewGuid(),
                SchoolId = school.Id,
                UserId = user.Id,
                Role = model.Role,
                IsActive = true,
                JoinedAtUtc = DateTime.UtcNow
            };

            _context.SchoolMemberships.Add(membership);

            await _context.SaveChangesAsync();

            TempData["Success"] =
                $"{user.FullName} was added to {school.Name} successfully.";

            return RedirectToAction(
                nameof(Index),
                new { schoolId = school.Id });
        }

        // Activate or deactivate membership.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(Guid id)
        {
            var membership = await _context.SchoolMemberships
                .Include(m => m.School)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (membership == null)
            {
                return NotFound();
            }

            membership.IsActive = !membership.IsActive;

            await _context.SaveChangesAsync();

            TempData["Success"] = membership.IsActive
                ? "Membership activated successfully."
                : "Membership deactivated successfully.";

            return RedirectToAction(
                nameof(Index),
                new { schoolId = membership.SchoolId });
        }

        // Load active schools into dropdown.
        private async Task LoadSchoolsAsync()
        {
            var schools = await _context.Schools
                .AsNoTracking()
                .Where(s => s.IsActive)
                .OrderBy(s => s.Name)
                .ToListAsync();

            ViewBag.Schools = new SelectList(
                schools,
                "Id",
                "Name");
        }

        // Available school roles.
        [NonAction]
        public string[] GetSchoolRoles()
        {
            return SchoolRoles;
        }
    }
}
