
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SchoolManagementSystem.Authorization;
using SchoolManagementSystem.Data;
using SchoolManagementSystem.Models;
using SchoolManagementSystem.Models.Entities;
using SchoolManagementSystem.Models.ViewModels;
using System.Text.RegularExpressions;

namespace SchoolManagementSystem.Controllers
{
    [Authorize(Roles = RoleConstants.SuperAdmin)]
    public class SchoolController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public SchoolController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: School
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var schools = await _context.Schools
                .AsNoTracking()
                .OrderBy(s => s.Name)
                .ToListAsync();

            return View(schools);
        }

        // GET: School/Details/{id}
        [HttpGet]
        public async Task<IActionResult> Details(Guid id)
        {
            var school = await _context.Schools
                .AsNoTracking()
                .Include(s => s.Settings)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (school == null)
                return NotFound();

            return View(school);
        }

        // GET: School/Create
        [HttpGet]
        public IActionResult Create()
        {
            return View(new SchoolFormViewModel());
        }

        // POST: School/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(SchoolFormViewModel model)
        {
            // Validate School Owner email
            if (string.IsNullOrWhiteSpace(model.OwnerEmail))
            {
                ModelState.AddModelError(
                    nameof(model.OwnerEmail),
                    "School Owner email is required.");
            }

            if (!ModelState.IsValid)
                return View(model);

            // Find registered user
            var ownerEmail = model.OwnerEmail.Trim();

            var owner = await _userManager.FindByEmailAsync(ownerEmail);

            if (owner == null)
            {
                ModelState.AddModelError(
                    nameof(model.OwnerEmail),
                    "No registered user found with this email.");

                return View(model);
            }

            // Check whether user is active
            if (!owner.IsActive)
            {
                ModelState.AddModelError(
                    nameof(model.OwnerEmail),
                    "This user account is inactive.");

                return View(model);
            }

            // Verify SchoolOwner role
            var isSchoolOwner = await _userManager.IsInRoleAsync(
                owner,
                RoleConstants.SchoolOwner);

            if (!isSchoolOwner)
            {
                ModelState.AddModelError(
                    nameof(model.OwnerEmail),
                    "This user does not have the SchoolOwner role.");

                return View(model);
            }

            var code = model.Code.Trim().ToUpperInvariant();
            var slug = GenerateSlug(model.Slug);

            if (string.IsNullOrWhiteSpace(slug))
            {
                ModelState.AddModelError(
                    nameof(model.Slug),
                    "Please enter a valid school slug.");

                return View(model);
            }

            if (await _context.Schools.AnyAsync(s => s.Code == code))
            {
                ModelState.AddModelError(
                    nameof(model.Code),
                    "This school code already exists.");

                return View(model);
            }

            if (await _context.Schools.AnyAsync(s => s.Slug == slug))
            {
                ModelState.AddModelError(
                    nameof(model.Slug),
                    "This school slug already exists.");

                return View(model);
            }

            // Create School
            var school = new School
            {
                Name = model.Name.Trim(),
                Code = code,
                Slug = slug,
                Email = model.Email?.Trim(),
                PhoneNumber = model.PhoneNumber?.Trim(),
                Address = model.Address?.Trim(),
                IsActive = true,
                CreatedAtUtc = DateTime.UtcNow
            };

            // Link School Owner with School
            var membership = new SchoolMembership
            {
                SchoolId = school.Id,
                UserId = owner.Id,
                Role = RoleConstants.SchoolOwner,
                IsActive = true,
                JoinedAtUtc = DateTime.UtcNow
            };

            _context.Schools.Add(school);
            _context.SchoolMemberships.Add(membership);

            // Both records are saved together
            await _context.SaveChangesAsync();

            TempData["Success"] =
                "School created and School Owner assigned successfully.";

            return RedirectToAction(nameof(Index));
        }

        // GET: School/Edit/{id}
        [HttpGet]
        public async Task<IActionResult> Edit(Guid id)
        {
            var school = await _context.Schools
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == id);

            if (school == null)
                return NotFound();

            var model = new SchoolFormViewModel
            {
                Name = school.Name,
                Code = school.Code,
                Slug = school.Slug,
                Email = school.Email,
                PhoneNumber = school.PhoneNumber,
                Address = school.Address
            };

            ViewBag.SchoolId = school.Id;

            return View(model);
        }

        // POST: School/Edit/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            Guid id,
            SchoolFormViewModel model)
        {
            ViewBag.SchoolId = id;

            if (!ModelState.IsValid)
                return View(model);

            var school = await _context.Schools
                .FirstOrDefaultAsync(s => s.Id == id);

            if (school == null)
                return NotFound();

            var code = model.Code.Trim().ToUpperInvariant();
            var slug = GenerateSlug(model.Slug);

            if (string.IsNullOrWhiteSpace(slug))
            {
                ModelState.AddModelError(
                    nameof(model.Slug),
                    "Please enter a valid school slug.");

                return View(model);
            }

            if (await _context.Schools.AnyAsync(
                s => s.Code == code && s.Id != id))
            {
                ModelState.AddModelError(
                    nameof(model.Code),
                    "This school code already exists.");

                return View(model);
            }

            if (await _context.Schools.AnyAsync(
                s => s.Slug == slug && s.Id != id))
            {
                ModelState.AddModelError(
                    nameof(model.Slug),
                    "This school slug already exists.");

                return View(model);
            }

            school.Name = model.Name.Trim();
            school.Code = code;
            school.Slug = slug;
            school.Email = model.Email?.Trim();
            school.PhoneNumber = model.PhoneNumber?.Trim();
            school.Address = model.Address?.Trim();

            await _context.SaveChangesAsync();

            TempData["Success"] = "School updated successfully.";

            return RedirectToAction(nameof(Index));
        }

        // POST: School/Deactivate/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Deactivate(Guid id)
        {
            var school = await _context.Schools
                .FirstOrDefaultAsync(s => s.Id == id);

            if (school == null)
                return NotFound();

            school.IsActive = false;

            await _context.SaveChangesAsync();

            TempData["Success"] = "School deactivated successfully.";

            return RedirectToAction(nameof(Index));
        }

        // Generate URL-friendly school slug
        private static string GenerateSlug(string value)
        {
            return Regex.Replace(
                value.Trim().ToLowerInvariant(),
                @"[^a-z0-9]+",
                "-").Trim('-');
        }
    }
}
