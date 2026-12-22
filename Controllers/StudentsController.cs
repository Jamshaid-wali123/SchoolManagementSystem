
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
    public class StudentsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        private static readonly string[] ManagementRoles =
        {
            "SchoolOwner",
            "Principal",
            "VicePrincipal",
            "AdmissionOfficer"
        };

        private static readonly string[] ViewRoles =
        {
            "SchoolOwner",
            "Principal",
            "VicePrincipal",
            "AdmissionOfficer",
            "Teacher",
            "ClassTeacher"
        };

        public StudentsController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // Display all students
        public async Task<IActionResult> Index(Guid schoolId)
        {
            var membership = await GetMembershipAsync(schoolId);

            if (membership == null ||
                !ViewRoles.Contains(membership.Role))
                return Forbid();

            var students = await _context.Students
                .AsNoTracking()
                .Include(s => s.SchoolClass)
                .Include(s => s.SchoolSection)
                .Where(s => s.SchoolId == schoolId)
                .OrderBy(s => s.FullName)
                .ToListAsync();

            ViewBag.SchoolId = schoolId;
            ViewBag.SchoolName = membership.School.Name;

            return View(students);
        }

        // Display individual student details
        public async Task<IActionResult> Details(Guid id)
        {
            var student = await _context.Students
                .AsNoTracking()
                .Include(s => s.School)
                .Include(s => s.SchoolClass)
                .Include(s => s.SchoolSection)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (student == null)
                return NotFound();

            var membership = await GetMembershipAsync(student.SchoolId);

            if (membership == null ||
                !ViewRoles.Contains(membership.Role))
                return Forbid();

            return View(student);
        }

        // Display registration form
        public async Task<IActionResult> Create(Guid schoolId)
        {
            var membership = await GetMembershipAsync(schoolId);

            if (membership == null ||
                !ManagementRoles.Contains(membership.Role))
                return Forbid();

            ViewBag.SchoolName = membership.School.Name;

            var model = new StudentCreateViewModel
            {
                SchoolId = schoolId,
                AdmissionDate = DateTime.Today
            };

            await LoadClassAndSectionListsAsync(
                schoolId, null, null);

            return View(model);
        }

        // Register student
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            StudentCreateViewModel model)
        {
            var membership = await GetMembershipAsync(model.SchoolId);

            if (membership == null ||
                !ManagementRoles.Contains(membership.Role))
                return Forbid();

            model.AdmissionNumber =
                model.AdmissionNumber?.Trim() ?? "";

            model.FullName =
                model.FullName?.Trim() ?? "";

            if (ModelState.IsValid)
            {
                bool duplicate = await _context.Students.AnyAsync(s =>
                    s.SchoolId == model.SchoolId &&
                    s.AdmissionNumber == model.AdmissionNumber);

                if (duplicate)
                {
                    ModelState.AddModelError(
                        nameof(model.AdmissionNumber),
                        "This admission number already exists in this school.");
                }
            }

            await ValidateClassAndSectionAsync(model);

            if (!ModelState.IsValid)
            {
                ViewBag.SchoolName = membership.School.Name;

                await LoadClassAndSectionListsAsync(
                    model.SchoolId,
                    model.SchoolClassId,
                    model.SchoolSectionId);

                return View(model);
            }

            var student = new Student
            {
                SchoolId = model.SchoolId,
                AdmissionNumber = model.AdmissionNumber,
                FullName = model.FullName,
                Gender = model.Gender,
                DateOfBirth = model.DateOfBirth,
                GuardianName = model.GuardianName,
                GuardianPhone = model.GuardianPhone,
                Address = model.Address,
                AdmissionDate = model.AdmissionDate,
                SchoolClassId = model.SchoolClassId,
                SchoolSectionId = model.SchoolSectionId,
                IsActive = true,
                CreatedAtUtc = DateTime.UtcNow
            };

            _context.Students.Add(student);
            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Student registered successfully.";

            return RedirectToAction(
                nameof(Index),
                new { schoolId = model.SchoolId });
        }

        // Return sections for the selected active class
        [HttpGet]
        public async Task<IActionResult> GetSections(
            Guid schoolClassId)
        {
            var schoolClass = await _context.SchoolClasses
                .AsNoTracking()
                .FirstOrDefaultAsync(c =>
                    c.Id == schoolClassId &&
                    c.IsActive);

            if (schoolClass == null)
                return NotFound();

            var membership =
                await GetMembershipAsync(schoolClass.SchoolId);

            if (membership == null ||
                !ManagementRoles.Contains(membership.Role))
                return Forbid();

            var sections = await _context.SchoolSections
                .AsNoTracking()
                .Where(s =>
                    s.SchoolClassId == schoolClassId &&
                    s.IsActive)
                .OrderBy(s => s.Name)
                .Select(s => new
                {
                    id = s.Id,
                    name = s.Name
                })
                .ToListAsync();

            return Json(sections);
        }

        // Display edit form
        public async Task<IActionResult> Edit(Guid id)
        {
            var student = await _context.Students
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == id);

            if (student == null)
                return NotFound();

            var membership =
                await GetMembershipAsync(student.SchoolId);

            if (membership == null ||
                !ManagementRoles.Contains(membership.Role))
                return Forbid();

            ViewBag.SchoolName = membership.School.Name;

            var model = new StudentCreateViewModel
            {
                SchoolId = student.SchoolId,
                AdmissionNumber = student.AdmissionNumber,
                FullName = student.FullName,
                Gender = student.Gender,
                DateOfBirth = student.DateOfBirth,
                GuardianName = student.GuardianName,
                GuardianPhone = student.GuardianPhone,
                Address = student.Address,
                AdmissionDate = student.AdmissionDate,
                SchoolClassId = student.SchoolClassId,
                SchoolSectionId = student.SchoolSectionId
            };

            await LoadClassAndSectionListsAsync(
                student.SchoolId,
                student.SchoolClassId,
                student.SchoolSectionId);

            return View(model);
        }

        // Update student
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            Guid id,
            StudentCreateViewModel model)
        {
            var student = await _context.Students
                .FirstOrDefaultAsync(s => s.Id == id);

            if (student == null)
                return NotFound();

            var membership =
                await GetMembershipAsync(student.SchoolId);

            if (membership == null ||
                !ManagementRoles.Contains(membership.Role))
                return Forbid();

            // Never allow a student to be moved to another school.
            model.SchoolId = student.SchoolId;

            model.AdmissionNumber =
                model.AdmissionNumber?.Trim() ?? "";

            model.FullName =
                model.FullName?.Trim() ?? "";

            if (ModelState.IsValid)
            {
                bool duplicate = await _context.Students.AnyAsync(s =>
                    s.SchoolId == student.SchoolId &&
                    s.AdmissionNumber == model.AdmissionNumber &&
                    s.Id != student.Id);

                if (duplicate)
                {
                    ModelState.AddModelError(
                        nameof(model.AdmissionNumber),
                        "This admission number already exists in this school.");
                }
            }

            await ValidateClassAndSectionAsync(model);

            if (!ModelState.IsValid)
            {
                ViewBag.SchoolName = membership.School.Name;

                await LoadClassAndSectionListsAsync(
                    student.SchoolId,
                    model.SchoolClassId,
                    model.SchoolSectionId);

                return View(model);
            }

            student.AdmissionNumber = model.AdmissionNumber;
            student.FullName = model.FullName;
            student.Gender = model.Gender;
            student.DateOfBirth = model.DateOfBirth;
            student.GuardianName = model.GuardianName;
            student.GuardianPhone = model.GuardianPhone;
            student.Address = model.Address;
            student.AdmissionDate = model.AdmissionDate;
            student.SchoolClassId = model.SchoolClassId;
            student.SchoolSectionId = model.SchoolSectionId;

            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Student information updated.";

            return RedirectToAction(
                nameof(Index),
                new { schoolId = student.SchoolId });
        }

        // Deactivate student
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Deactivate(Guid id)
        {
            var student = await _context.Students
                .FirstOrDefaultAsync(s => s.Id == id);

            if (student == null)
                return NotFound();

            var membership =
                await GetMembershipAsync(student.SchoolId);

            if (membership == null ||
                !ManagementRoles.Contains(membership.Role))
                return Forbid();

            student.IsActive = false;

            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Student deactivated successfully.";

            return RedirectToAction(
                nameof(Index),
                new { schoolId = student.SchoolId });
        }

        // Validate class and section assignments
        private async Task ValidateClassAndSectionAsync(
            StudentCreateViewModel model)
        {
            if (model.SchoolClassId == null)
            {
                if (model.SchoolSectionId != null)
                {
                    ModelState.AddModelError(
                        nameof(model.SchoolSectionId),
                        "Select a class before selecting a section.");
                }

                return;
            }

            var schoolClass = await _context.SchoolClasses
                .AsNoTracking()
                .FirstOrDefaultAsync(c =>
                    c.Id == model.SchoolClassId.Value &&
                    c.SchoolId == model.SchoolId &&
                    c.IsActive);

            if (schoolClass == null)
            {
                ModelState.AddModelError(
                    nameof(model.SchoolClassId),
                    "The selected class is invalid or inactive.");

                return;
            }

            if (model.SchoolSectionId != null)
            {
                bool validSection =
                    await _context.SchoolSections.AnyAsync(s =>
                        s.Id == model.SchoolSectionId.Value &&
                        s.SchoolClassId == schoolClass.Id &&
                        s.IsActive);

                if (!validSection)
                {
                    ModelState.AddModelError(
                        nameof(model.SchoolSectionId),
                        "The selected section does not belong to this class or is inactive.");
                }
            }
        }

        // Load class and section dropdown lists safely
        private async Task LoadClassAndSectionListsAsync(
            Guid schoolId,
            Guid? selectedClassId,
            Guid? selectedSectionId)
        {
            var classes = await _context.SchoolClasses
                .AsNoTracking()
                .Where(c =>
                    c.SchoolId == schoolId &&
                    c.IsActive)
                .OrderBy(c => c.Name)
                .ToListAsync();

            ViewBag.Classes = new SelectList(
                classes,
                "Id",
                "Name",
                selectedClassId);

            List<SchoolSection> sections = new();

            if (selectedClassId != null)
            {
                // Only load sections from an active class
                // belonging to this school.
                sections = await _context.SchoolSections
                    .AsNoTracking()
                    .Where(s =>
                        s.SchoolClassId == selectedClassId.Value &&
                        s.SchoolClass.SchoolId == schoolId &&
                        s.SchoolClass.IsActive &&
                        s.IsActive)
                    .OrderBy(s => s.Name)
                    .ToListAsync();
            }

            ViewBag.Sections = new SelectList(
                sections,
                "Id",
                "Name",
                selectedSectionId);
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
