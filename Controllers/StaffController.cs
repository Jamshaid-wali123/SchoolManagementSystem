
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SchoolManagementSystem.Data;
using SchoolManagementSystem.Models;
using SchoolManagementSystem.Models.Entities;
using SchoolManagementSystem.Models.ViewModels;

namespace SchoolManagementSystem.Controllers
{
    [Authorize]
    public class StaffController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        private static readonly string[] ManagementRoles =
        {
            "SchoolOwner",
            "Principal",
            "VicePrincipal"
        };

        private static readonly string[] AssignableStaffRoles =
        {
            "Teacher",
            "ClassTeacher",
            "Accountant",
            "AdmissionOfficer",
            "Librarian",
            "TransportManager",
            "Receptionist"
        };

        public StaffController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        [HttpGet]
        public async Task<IActionResult> Index(Guid schoolId)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null || !user.IsActive)
                return Forbid();

            var currentMembership =
                await GetManagementMembershipAsync(schoolId, user.Id);

            if (currentMembership == null)
                return Forbid();

            var memberships = await _context.SchoolMemberships
                .AsNoTracking()
                .Include(m => m.User)
                .Where(m =>
                    m.SchoolId == schoolId &&
                    m.Role != "Student" &&
                    m.Role != "Parent")
                .OrderBy(m => m.User.FullName)
                .ToListAsync();

            var model = new StaffIndexViewModel
            {
                SchoolId = schoolId,
                SchoolName = currentMembership.School.Name,

                StaffMembers = memberships.Select(m =>
                    new StaffMemberViewModel
                    {
                        UserId = m.UserId,
                        FullName = m.User.FullName,
                        Email = m.User.Email ?? string.Empty,
                        Role = m.Role,
                        IsActive = m.IsActive && m.User.IsActive,
                        JoinedAtUtc = m.JoinedAtUtc
                    }).ToList()
            };

            model.TotalStaff = model.StaffMembers.Count;
            model.ActiveStaff = model.StaffMembers.Count(s => s.IsActive);
            model.InactiveStaff = model.StaffMembers.Count(s => !s.IsActive);

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Details(Guid schoolId, string userId)
        {
            var currentUser = await _userManager.GetUserAsync(User);

            if (currentUser == null || !currentUser.IsActive)
                return Forbid();

            var currentMembership =
                await GetManagementMembershipAsync(schoolId, currentUser.Id);

            if (currentMembership == null)
                return Forbid();

            var staffMembership = await _context.SchoolMemberships
                .AsNoTracking()
                .Include(m => m.User)
                .Include(m => m.School)
                .FirstOrDefaultAsync(m =>
                    m.SchoolId == schoolId &&
                    m.UserId == userId &&
                    m.Role != "Student" &&
                    m.Role != "Parent");

            if (staffMembership == null)
                return NotFound();

            var model = new StaffMemberViewModel
            {
                UserId = staffMembership.UserId,
                FullName = staffMembership.User.FullName,
                Email = staffMembership.User.Email ?? string.Empty,
                Role = staffMembership.Role,
                IsActive = staffMembership.IsActive &&
                           staffMembership.User.IsActive,
                JoinedAtUtc = staffMembership.JoinedAtUtc
            };

            ViewBag.SchoolId = schoolId;
            ViewBag.SchoolName = staffMembership.School.Name;

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Create(Guid schoolId)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null || !user.IsActive)
                return Forbid();

            var membership =
                await GetManagementMembershipAsync(schoolId, user.Id);

            if (membership == null)
                return Forbid();

            await LoadStaffRolesAsync();

            ViewBag.SchoolName = membership.School.Name;

            return View(new StaffCreateViewModel
            {
                SchoolId = schoolId
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(StaffCreateViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null || !user.IsActive)
                return Forbid();

            var managementMembership =
                await GetManagementMembershipAsync(model.SchoolId, user.Id);

            if (managementMembership == null)
                return Forbid();

            await LoadStaffRolesAsync();

            ViewBag.SchoolName = managementMembership.School.Name;

            if (!AssignableStaffRoles.Contains(model.Role))
            {
                ModelState.AddModelError(
                    nameof(model.Role),
                    "Please select a valid staff role.");
            }

            if (!ModelState.IsValid)
                return View(model);

            var staffUser = await _userManager.FindByEmailAsync(
                model.UserEmail.Trim());

            if (staffUser == null)
            {
                ModelState.AddModelError(
                    nameof(model.UserEmail),
                    "No registered user was found with this email.");

                return View(model);
            }

            if (!staffUser.IsActive)
            {
                ModelState.AddModelError(
                    nameof(model.UserEmail),
                    "This user account is inactive.");

                return View(model);
            }

            if (!await _userManager.IsInRoleAsync(staffUser, model.Role))
            {
                ModelState.AddModelError(
                    nameof(model.Role),
                    $"This user does not have the {model.Role} Identity role.");

                return View(model);
            }

            var alreadyMember = await _context.SchoolMemberships
                .AnyAsync(m =>
                    m.SchoolId == model.SchoolId &&
                    m.UserId == staffUser.Id);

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
                SchoolId = model.SchoolId,
                UserId = staffUser.Id,
                Role = model.Role,
                IsActive = true,
                JoinedAtUtc = DateTime.UtcNow
            };

            _context.SchoolMemberships.Add(membership);

            await _context.SaveChangesAsync();

            TempData["Success"] =
                $"{staffUser.FullName} was added to the school successfully.";

            return RedirectToAction(
                nameof(Index),
                new { schoolId = model.SchoolId });
        }

        // EDIT STAFF - GET
        [HttpGet]
        public async Task<IActionResult> Edit(Guid schoolId, string userId)
        {
            var currentUser = await _userManager.GetUserAsync(User);

            if (currentUser == null || !currentUser.IsActive)
                return Forbid();

            var currentMembership =
                await GetManagementMembershipAsync(schoolId, currentUser.Id);

            if (currentMembership == null)
                return Forbid();

            var staffMembership = await _context.SchoolMemberships
                .AsNoTracking()
                .Include(m => m.User)
                .FirstOrDefaultAsync(m =>
                    m.SchoolId == schoolId &&
                    m.UserId == userId);

            if (staffMembership == null)
                return NotFound();

            if (!AssignableStaffRoles.Contains(staffMembership.Role))
                return Forbid();

            await LoadStaffRolesAsync();

            var model = new StaffEditViewModel
            {
                SchoolId = schoolId,
                UserId = staffMembership.UserId,
                FullName = staffMembership.User.FullName,
                Email = staffMembership.User.Email ?? string.Empty,
                Role = staffMembership.Role
            };

            ViewBag.SchoolName = currentMembership.School.Name;

            return View(model);
        }

        // EDIT STAFF - POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(StaffEditViewModel model)
        {
            var currentUser = await _userManager.GetUserAsync(User);

            if (currentUser == null || !currentUser.IsActive)
                return Forbid();

            var currentMembership =
                await GetManagementMembershipAsync(model.SchoolId, currentUser.Id);

            if (currentMembership == null)
                return Forbid();

            await LoadStaffRolesAsync();

            ViewBag.SchoolName = currentMembership.School.Name;

            var staffMembership = await _context.SchoolMemberships
                .Include(m => m.User)
                .FirstOrDefaultAsync(m =>
                    m.SchoolId == model.SchoolId &&
                    m.UserId == model.UserId);

            if (staffMembership == null)
                return NotFound();

            if (!AssignableStaffRoles.Contains(staffMembership.Role))
                return Forbid();

            model.FullName = staffMembership.User.FullName;
            model.Email = staffMembership.User.Email ?? string.Empty;

            if (!AssignableStaffRoles.Contains(model.Role))
            {
                ModelState.AddModelError(
                    nameof(model.Role),
                    "Please select a valid staff role.");
            }

            if (!ModelState.IsValid)
                return View(model);

            if (!await _userManager.IsInRoleAsync(
                staffMembership.User, model.Role))
            {
                ModelState.AddModelError(
                    nameof(model.Role),
                    $"This user does not have the {model.Role} Identity role.");

                return View(model);
            }

            staffMembership.Role = model.Role;

            await _context.SaveChangesAsync();

            TempData["Success"] =
                $"{staffMembership.User.FullName}'s role was updated successfully.";

            return RedirectToAction(
                nameof(Index),
                new { schoolId = model.SchoolId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(
            Guid schoolId,
            string userId)
        {
            var currentUser = await _userManager.GetUserAsync(User);

            if (currentUser == null || !currentUser.IsActive)
                return Forbid();

            var currentMembership =
                await GetManagementMembershipAsync(schoolId, currentUser.Id);

            if (currentMembership == null)
                return Forbid();

            var staffMembership = await _context.SchoolMemberships
                .FirstOrDefaultAsync(m =>
                    m.SchoolId == schoolId &&
                    m.UserId == userId);

            if (staffMembership == null)
                return NotFound();

            if (!AssignableStaffRoles.Contains(staffMembership.Role))
                return Forbid();

            staffMembership.IsActive = !staffMembership.IsActive;

            await _context.SaveChangesAsync();

            TempData["Success"] = staffMembership.IsActive
                ? "Staff member activated successfully."
                : "Staff member deactivated successfully.";

            return RedirectToAction(
                nameof(Index),
                new { schoolId });
        }

        private async Task<SchoolMembership?> GetManagementMembershipAsync(
            Guid schoolId,
            string userId)
        {
            var membership = await _context.SchoolMemberships
                .Include(m => m.School)
                .FirstOrDefaultAsync(m =>
                    m.SchoolId == schoolId &&
                    m.UserId == userId &&
                    m.IsActive &&
                    m.School.IsActive);

            if (membership == null ||
                !ManagementRoles.Contains(membership.Role))
            {
                return null;
            }

            return membership;
        }

        private Task LoadStaffRolesAsync()
        {
            ViewBag.StaffRoles = AssignableStaffRoles
                .Select(role => new SelectListItem
                {
                    Value = role,
                    Text = role
                })
                .ToList();

            return Task.CompletedTask;
        }
    }
}
