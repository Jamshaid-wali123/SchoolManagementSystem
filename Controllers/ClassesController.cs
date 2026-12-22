
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SchoolManagementSystem.Data;
using SchoolManagementSystem.Models;
using SchoolManagementSystem.Models.Entities;
using SchoolManagementSystem.Models.ViewModels;

namespace SchoolManagementSystem.Controllers
{
    [Authorize]
    public class ClassesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        private static readonly string[] ManagementRoles =
        {
            "SchoolOwner",
            "Principal",
            "VicePrincipal"
        };

        public ClassesController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // Display all classes of a school
        public async Task<IActionResult> Index(Guid schoolId)
        {
            var membership = await GetMembershipAsync(schoolId);

            if (membership == null ||
                !ManagementRoles.Contains(membership.Role))
                return Forbid();

            var classes = await _context.SchoolClasses
                .AsNoTracking()
                .Include(c => c.Sections)
                .Where(c => c.SchoolId == schoolId)
                .OrderBy(c => c.Name)
                .ToListAsync();

            ViewBag.SchoolId = schoolId;
            ViewBag.SchoolName = membership.School.Name;

            return View(classes);
        }

        // Display create form
        public async Task<IActionResult> Create(Guid schoolId)
        {
            var membership = await GetMembershipAsync(schoolId);

            if (membership == null ||
                !ManagementRoles.Contains(membership.Role))
                return Forbid();

            ViewBag.SchoolName = membership.School.Name;

            return View(new SchoolClassCreateViewModel
            {
                SchoolId = schoolId
            });
        }

        // Create new class
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            SchoolClassCreateViewModel model)
        {
            var membership = await GetMembershipAsync(model.SchoolId);

            if (membership == null ||
                !ManagementRoles.Contains(membership.Role))
                return Forbid();

            model.Name = model.Name?.Trim() ?? "";

            if (ModelState.IsValid)
            {
                bool exists = await _context.SchoolClasses.AnyAsync(c =>
                    c.SchoolId == model.SchoolId &&
                    c.Name == model.Name);

                if (exists)
                {
                    ModelState.AddModelError(
                        nameof(model.Name),
                        "This class already exists in this school.");
                }
            }

            if (!ModelState.IsValid)
            {
                ViewBag.SchoolName = membership.School.Name;
                return View(model);
            }

            var schoolClass = new SchoolClass
            {
                SchoolId = model.SchoolId,
                Name = model.Name,
                Description = model.Description?.Trim(),
                IsActive = true,
                CreatedAtUtc = DateTime.UtcNow
            };

            _context.SchoolClasses.Add(schoolClass);

            await _context.SaveChangesAsync();

            TempData["Success"] = "Class created successfully.";

            return RedirectToAction(
                nameof(Index),
                new { schoolId = model.SchoolId });
        }

        // Display edit form
        public async Task<IActionResult> Edit(Guid id)
        {
            var schoolClass = await _context.SchoolClasses
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == id);

            if (schoolClass == null)
                return NotFound();

            var membership = await GetMembershipAsync(
                schoolClass.SchoolId);

            if (membership == null ||
                !ManagementRoles.Contains(membership.Role))
                return Forbid();

            ViewBag.SchoolName = membership.School.Name;

            return View(new SchoolClassCreateViewModel
            {
                SchoolId = schoolClass.SchoolId,
                Name = schoolClass.Name,
                Description = schoolClass.Description
            });
        }

        // Update class
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            Guid id,
            SchoolClassCreateViewModel model)
        {
            var schoolClass = await _context.SchoolClasses
                .FirstOrDefaultAsync(c => c.Id == id);

            if (schoolClass == null)
                return NotFound();

            var membership = await GetMembershipAsync(
                schoolClass.SchoolId);

            if (membership == null ||
                !ManagementRoles.Contains(membership.Role))
                return Forbid();

            model.SchoolId = schoolClass.SchoolId;
            model.Name = model.Name?.Trim() ?? "";

            if (ModelState.IsValid)
            {
                bool exists = await _context.SchoolClasses.AnyAsync(c =>
                    c.SchoolId == schoolClass.SchoolId &&
                    c.Name == model.Name &&
                    c.Id != schoolClass.Id);

                if (exists)
                {
                    ModelState.AddModelError(
                        nameof(model.Name),
                        "This class name already exists.");
                }
            }

            if (!ModelState.IsValid)
            {
                ViewBag.SchoolName = membership.School.Name;
                return View(model);
            }

            schoolClass.Name = model.Name;
            schoolClass.Description = model.Description?.Trim();

            await _context.SaveChangesAsync();

            TempData["Success"] = "Class updated successfully.";

            return RedirectToAction(
                nameof(Index),
                new { schoolId = schoolClass.SchoolId });
        }

        // Deactivate class
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Deactivate(Guid id)
        {
            var schoolClass = await _context.SchoolClasses
                .FirstOrDefaultAsync(c => c.Id == id);

            if (schoolClass == null)
                return NotFound();

            var membership = await GetMembershipAsync(
                schoolClass.SchoolId);

            if (membership == null ||
                !ManagementRoles.Contains(membership.Role))
                return Forbid();

            schoolClass.IsActive = false;

            await _context.SaveChangesAsync();

            TempData["Success"] = "Class deactivated successfully.";

            return RedirectToAction(
                nameof(Index),
                new { schoolId = schoolClass.SchoolId });
        }

        // Check active school membership
        private async Task<SchoolMembership?> GetMembershipAsync(
            Guid schoolId)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null || !user.IsActive)
                return null;

            return await _context.SchoolMemberships
                .Include(m => m.School)
                .FirstOrDefaultAsync(m =>
                    m.SchoolId == schoolId &&
                    m.UserId == user.Id &&
                    m.IsActive &&
                    m.School.IsActive);
        }
    }
}
