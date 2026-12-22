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
    public class AttendanceController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        private static readonly string[] AllowedRoles =
        {
            "SchoolOwner",
            "Principal",
            "VicePrincipal",
            "Teacher",
            "ClassTeacher"
        };

        private static readonly string[] AttendanceStatuses =
        {
            "Present",
            "Absent",
            "Late",
            "Leave"
        };

        public AttendanceController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Attendance
        public async Task<IActionResult> Index(
            Guid schoolId,
            Guid? schoolClassId,
            Guid? schoolSectionId,
            DateTime? attendanceDate)
        {
            var membership = await GetMembershipAsync(schoolId);

            if (membership == null)
                return Forbid();

            var selectedDate = attendanceDate?.Date ?? DateTime.Today;

            await LoadDropdownsAsync(
                schoolId,
                schoolClassId,
                schoolSectionId);

            var model = new AttendanceViewModel
            {
                SchoolId = schoolId,
                SchoolClassId = schoolClassId ?? Guid.Empty,
                SchoolSectionId = schoolSectionId,
                AttendanceDate = selectedDate
            };

            if (!schoolClassId.HasValue)
                return View(model);

            var schoolClass = await _context.SchoolClasses
                .FirstOrDefaultAsync(c =>
                    c.Id == schoolClassId.Value &&
                    c.SchoolId == schoolId &&
                    c.IsActive);

            if (schoolClass == null)
                return NotFound("The selected class was not found.");

            if (schoolSectionId.HasValue)
            {
                var sectionExists = await _context.SchoolSections
                    .AnyAsync(s =>
                        s.Id == schoolSectionId.Value &&
                        s.SchoolClassId == schoolClassId.Value &&
                        s.IsActive);

                if (!sectionExists)
                    return NotFound("The selected section was not found.");
            }

            var studentsQuery = _context.Students
                .Where(s =>
                    s.SchoolId == schoolId &&
                    s.SchoolClassId == schoolClassId.Value &&
                    s.IsActive);

            if (schoolSectionId.HasValue)
            {
                studentsQuery = studentsQuery.Where(s =>
                    s.SchoolSectionId == schoolSectionId.Value);
            }

            var students = await studentsQuery
                .OrderBy(s => s.FullName)
                .ToListAsync();

            var studentIds = students.Select(s => s.Id).ToList();

            var existingAttendance = await _context.Attendances
                .Where(a =>
                    a.SchoolId == schoolId &&
                    a.AttendanceDate == selectedDate &&
                    studentIds.Contains(a.StudentId))
                .ToListAsync();

            foreach (var student in students)
            {
                var existingRecord = existingAttendance
                    .FirstOrDefault(a => a.StudentId == student.Id);

                model.Students.Add(new StudentAttendanceItemViewModel
                {
                    StudentId = student.Id,
                    AdmissionNumber = student.AdmissionNumber,
                    StudentName = student.FullName,
                    Status = existingRecord?.Status ?? "Present",
                    Remarks = existingRecord?.Remarks
                });
            }

            return View(model);
        }

        // POST: Attendance/Save
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Save(AttendanceViewModel model)
        {
            var membership = await GetMembershipAsync(model.SchoolId);

            if (membership == null)
                return Forbid();

            if (model.SchoolClassId == Guid.Empty)
            {
                ModelState.AddModelError(
                    nameof(model.SchoolClassId),
                    "Please select a class.");
            }

            if (!ModelState.IsValid)
            {
                await LoadDropdownsAsync(
                    model.SchoolId,
                    model.SchoolClassId,
                    model.SchoolSectionId);

                return View("Index", model);
            }

            var schoolClass = await _context.SchoolClasses
                .FirstOrDefaultAsync(c =>
                    c.Id == model.SchoolClassId &&
                    c.SchoolId == model.SchoolId &&
                    c.IsActive);

            if (schoolClass == null)
                return NotFound("The selected class was not found.");

            if (model.SchoolSectionId.HasValue)
            {
                var sectionExists = await _context.SchoolSections
                    .AnyAsync(s =>
                        s.Id == model.SchoolSectionId.Value &&
                        s.SchoolClassId == model.SchoolClassId &&
                        s.IsActive);

                if (!sectionExists)
                    return BadRequest("The selected section is invalid.");
            }

            if (model.Students == null || model.Students.Count == 0)
            {
                TempData["Error"] =
                    "There are no students to save attendance for.";

                return RedirectToAction(nameof(Index), new
                {
                    schoolId = model.SchoolId,
                    schoolClassId = model.SchoolClassId,
                    schoolSectionId = model.SchoolSectionId,
                    attendanceDate = model.AttendanceDate.ToString("yyyy-MM-dd")
                });
            }

            var submittedStudentIds = model.Students
                .Select(s => s.StudentId)
                .ToList();

            if (submittedStudentIds.Distinct().Count() != submittedStudentIds.Count)
                return BadRequest("Duplicate student records were submitted.");

            var validStudentsQuery = _context.Students
                .Where(s =>
                    s.SchoolId == model.SchoolId &&
                    s.SchoolClassId == model.SchoolClassId &&
                    s.IsActive &&
                    submittedStudentIds.Contains(s.Id));

            if (model.SchoolSectionId.HasValue)
            {
                validStudentsQuery = validStudentsQuery.Where(s =>
                    s.SchoolSectionId == model.SchoolSectionId.Value);
            }

            var validStudents = await validStudentsQuery
                .Select(s => s.Id)
                .ToListAsync();

            if (validStudents.Count != submittedStudentIds.Count)
            {
                return BadRequest(
                    "One or more submitted students do not belong to the selected class or section.");
            }

            foreach (var student in model.Students)
            {
                if (!AttendanceStatuses.Contains(student.Status))
                {
                    ModelState.AddModelError(
                        nameof(student.Status),
                        "An invalid attendance status was submitted.");
                }
            }

            if (!ModelState.IsValid)
            {
                await LoadDropdownsAsync(
                    model.SchoolId,
                    model.SchoolClassId,
                    model.SchoolSectionId);

                return View("Index", model);
            }

            var attendanceDate = model.AttendanceDate.Date;

            var existingRecords = await _context.Attendances
                .Where(a =>
                    a.SchoolId == model.SchoolId &&
                    a.AttendanceDate == attendanceDate &&
                    submittedStudentIds.Contains(a.StudentId))
                .ToListAsync();

            var userId = _userManager.GetUserId(User);

            if (string.IsNullOrEmpty(userId))
                return Forbid();

            foreach (var student in model.Students)
            {
                var record = existingRecords.FirstOrDefault(a =>
                    a.StudentId == student.StudentId);

                if (record == null)
                {
                    record = new Attendance
                    {
                        SchoolId = model.SchoolId,
                        StudentId = student.StudentId,
                        AttendanceDate = attendanceDate,
                        MarkedByUserId = userId,
                        CreatedAtUtc = DateTime.UtcNow
                    };

                    _context.Attendances.Add(record);
                }

                record.Status = student.Status;
                record.Remarks = student.Remarks?.Trim();
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = "Attendance saved successfully.";

            return RedirectToAction(nameof(Index), new
            {
                schoolId = model.SchoolId,
                schoolClassId = model.SchoolClassId,
                schoolSectionId = model.SchoolSectionId,
                attendanceDate = attendanceDate.ToString("yyyy-MM-dd")
            });
        }

        // GET: Attendance/History
        public async Task<IActionResult> History(
            AttendanceHistoryViewModel model)
        {
            var membership = await GetMembershipAsync(model.SchoolId);

            if (membership == null)
                return Forbid();

            var school = await _context.Schools
                .FirstOrDefaultAsync(s => s.Id == model.SchoolId);

            if (school == null)
                return NotFound();

            model.SchoolName = school.Name;

            await LoadHistoryDropdownsAsync(
                model.SchoolId,
                model.SchoolClassId,
                model.SchoolSectionId);

            var query = _context.Attendances
                .AsNoTracking()
                .Where(a => a.SchoolId == model.SchoolId);

            if (model.SchoolClassId.HasValue)
            {
                query = query.Where(a =>
                    a.Student.SchoolClassId == model.SchoolClassId.Value);
            }

            if (model.SchoolSectionId.HasValue)
            {
                query = query.Where(a =>
                    a.Student.SchoolSectionId == model.SchoolSectionId.Value);
            }

            if (model.FromDate.HasValue)
            {
                query = query.Where(a =>
                    a.AttendanceDate >= model.FromDate.Value.Date);
            }

            if (model.ToDate.HasValue)
            {
                query = query.Where(a =>
                    a.AttendanceDate <= model.ToDate.Value.Date);
            }

            var records = await query
                .OrderByDescending(a => a.AttendanceDate)
                .ThenBy(a => a.Student.FullName)
                .Select(a => new AttendanceHistoryItemViewModel
                {
                    AttendanceId = a.Id,
                    AdmissionNumber = a.Student.AdmissionNumber,
                    StudentName = a.Student.FullName,
                    ClassName = a.Student.SchoolClass != null
                        ? a.Student.SchoolClass.Name
                        : "Not Assigned",
                    SectionName = a.Student.SchoolSection != null
                        ? a.Student.SchoolSection.Name
                        : "Not Assigned",
                    AttendanceDate = a.AttendanceDate,
                    Status = a.Status,
                    Remarks = a.Remarks
                })
                .ToListAsync();

            model.Records = records;

            model.TotalRecords = records.Count;
            model.PresentCount = records.Count(r => r.Status == "Present");
            model.AbsentCount = records.Count(r => r.Status == "Absent");
            model.LateCount = records.Count(r => r.Status == "Late");
            model.LeaveCount = records.Count(r => r.Status == "Leave");

            return View(model);
        }

        // Load attendance class and section dropdowns
        private async Task LoadDropdownsAsync(
            Guid schoolId,
            Guid? selectedClassId,
            Guid? selectedSectionId)
        {
            var school = await _context.Schools
                .FirstOrDefaultAsync(s => s.Id == schoolId);

            ViewBag.SchoolName = school?.Name ?? "School";

            var classes = await _context.SchoolClasses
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

            var sections = new List<SchoolSection>();

            if (selectedClassId.HasValue)
            {
                sections = await _context.SchoolSections
                    .Where(s =>
                        s.SchoolClassId == selectedClassId.Value &&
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

        // Load dropdowns for attendance history
        private async Task LoadHistoryDropdownsAsync(
            Guid schoolId,
            Guid? selectedClassId,
            Guid? selectedSectionId)
        {
            var classes = await _context.SchoolClasses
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

            var sections = new List<SchoolSection>();

            if (selectedClassId.HasValue)
            {
                sections = await _context.SchoolSections
                    .Where(s =>
                        s.SchoolClassId == selectedClassId.Value &&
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

        // Verify current user's active school membership
        private async Task<SchoolMembership?> GetMembershipAsync(
            Guid schoolId)
        {
            var userId = _userManager.GetUserId(User);

            if (string.IsNullOrEmpty(userId))
                return null;

            var user = await _userManager.FindByIdAsync(userId);

            if (user == null || !user.IsActive)
                return null;

            return await _context.SchoolMemberships
                .Include(m => m.School)
                .FirstOrDefaultAsync(m =>
                    m.SchoolId == schoolId &&
                    m.UserId == userId &&
                    m.IsActive &&
                    m.School.IsActive &&
                    AllowedRoles.Contains(m.Role));
        }
    }
}