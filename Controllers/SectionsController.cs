
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SchoolManagementSystem.Authorization;
using SchoolManagementSystem.Data;
using SchoolManagementSystem.Models;
using SchoolManagementSystem.Models.Entities;
using SchoolManagementSystem.Models.ViewModels;

namespace SchoolManagementSystem.Controllers
{
    [Authorize]
    public class SectionsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        private static readonly string[] ManagementRoles =
        {
            RoleConstants.SchoolOwner,
            RoleConstants.Principal,
            RoleConstants.VicePrincipal
        };

        public SectionsController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Sections?schoolClassId=...
        public async Task<IActionResult> Index(Guid schoolClassId)
        {
            var schoolClass = await GetAuthorizedClassAsync(schoolClassId);

            if (schoolClass == null)
                return Forbid();

            var sections = await _context.SchoolSections
                .Where(s => s.SchoolClassId == schoolClassId)
                .OrderBy(s => s.Name)
                .ToListAsync();

            ViewBag.ClassId = schoolClass.Id;
            ViewBag.ClassName = schoolClass.Name;
            ViewBag.SchoolId = schoolClass.SchoolId;

            return View(sections);
        }

        // GET: Sections/Create
        public async Task<IActionResult> Create(Guid schoolClassId)
        {
            var schoolClass = await GetAuthorizedClassAsync(schoolClassId);

            if (schoolClass == null)
                return Forbid();

            ViewBag.ClassName = schoolClass.Name;

            return View(new SchoolSectionCreateViewModel
            {
                SchoolClassId = schoolClass.Id
            });
        }

        // POST: Sections/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            SchoolSectionCreateViewModel model)
        {
            var schoolClass =
                await GetAuthorizedClassAsync(model.SchoolClassId);

            if (schoolClass == null)
                return Forbid();

            model.Name = model.Name?.Trim() ?? string.Empty;
            model.Description = model.Description?.Trim();

            if (await _context.SchoolSections.AnyAsync(s =>
                s.SchoolClassId == model.SchoolClassId &&
                s.Name == model.Name))
            {
                ModelState.AddModelError(
                    nameof(model.Name),
                    "This section already exists in this class.");
            }

            if (!ModelState.IsValid)
            {
                ViewBag.ClassName = schoolClass.Name;
                return View(model);
            }

            var section = new SchoolSection
            {
                SchoolClassId = schoolClass.Id,
                Name = model.Name,
                Description = model.Description,
                IsActive = true,
                CreatedAtUtc = DateTime.UtcNow
            };

            _context.SchoolSections.Add(section);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Section created successfully.";

            return RedirectToAction(
                nameof(Index),
                new { schoolClassId = schoolClass.Id });
        }

        // GET: Sections/Edit/5
        public async Task<IActionResult> Edit(Guid id)
        {
            var section = await _context.SchoolSections
                .FirstOrDefaultAsync(s => s.Id == id);

            if (section == null)
                return NotFound();

            var schoolClass =
                await GetAuthorizedClassAsync(section.SchoolClassId);

            if (schoolClass == null)
                return Forbid();

            ViewBag.ClassName = schoolClass.Name;

            var model = new SchoolSectionCreateViewModel
            {
                SchoolClassId = section.SchoolClassId,
                Name = section.Name,
                Description = section.Description
            };

            ViewBag.SectionId = section.Id;

            return View(model);
        }

        // POST: Sections/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            Guid id,
            SchoolSectionCreateViewModel model)
        {
            var section = await _context.SchoolSections
                .FirstOrDefaultAsync(s => s.Id == id);

            if (section == null)
                return NotFound();

            var schoolClass =
                await GetAuthorizedClassAsync(section.SchoolClassId);

            if (schoolClass == null)
                return Forbid();

            model.Name = model.Name?.Trim() ?? string.Empty;
            model.Description = model.Description?.Trim();

            if (model.SchoolClassId != section.SchoolClassId)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Invalid class selection.");
            }

            if (await _context.SchoolSections.AnyAsync(s =>
                s.SchoolClassId == section.SchoolClassId &&
                s.Name == model.Name &&
                s.Id != id))
            {
                ModelState.AddModelError(
                    nameof(model.Name),
                    "This section already exists in this class.");
            }

            if (!ModelState.IsValid)
            {
                ViewBag.ClassName = schoolClass.Name;
                ViewBag.SectionId = id;
                return View(model);
            }

            section.Name = model.Name;
            section.Description = model.Description;

            await _context.SaveChangesAsync();

            TempData["Success"] = "Section updated successfully.";

            return RedirectToAction(
                nameof(Index),
                new { schoolClassId = section.SchoolClassId });
        }

        // POST: Sections/Deactivate
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Deactivate(Guid id)
        {
            var section = await _context.SchoolSections
                .FirstOrDefaultAsync(s => s.Id == id);

            if (section == null)
                return NotFound();

            var schoolClass =
                await GetAuthorizedClassAsync(section.SchoolClassId);

            if (schoolClass == null)
                return Forbid();

            section.IsActive = false;

            await _context.SaveChangesAsync();

            TempData["Success"] = "Section deactivated successfully.";

            return RedirectToAction(
                nameof(Index),
                new { schoolClassId = section.SchoolClassId });
        }

        // Verify that the current user can manage this class.
        private async Task<SchoolClass?> GetAuthorizedClassAsync(
            Guid schoolClassId)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null || !user.IsActive)
                return null;

            var schoolClass = await _context.SchoolClasses
                .Include(c => c.School)
                .FirstOrDefaultAsync(c =>
                    c.Id == schoolClassId &&
                    c.School.IsActive);

            if (schoolClass == null)
                return null;

            var hasPermission = await _context.SchoolMemberships
                .AnyAsync(m =>
                    m.SchoolId == schoolClass.SchoolId &&
                    m.UserId == user.Id &&
                    m.IsActive &&
                    ManagementRoles.Contains(m.Role));

            return hasPermission ? schoolClass : null;
        }
    }
}
