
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
    public class StaffAttendanceController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        private static readonly string[] ManagementRoles =
        {
            "SchoolOwner",
            "Principal",
            "VicePrincipal"
        };

        private static readonly string[] StaffRoles =
        {
            "Teacher",
            "ClassTeacher",
            "Accountant",
            "AdmissionOfficer",
            "Librarian",
            "TransportManager",
            "Receptionist"
        };

        private static readonly string[] AttendanceStatuses =
        {
            "Present",
            "Absent",
            "Late",
            "Half Day"
        };

        public StaffAttendanceController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // MARK ATTENDANCE
        [HttpGet]
        public async Task<IActionResult> Index(
            Guid schoolId,
            DateTime? attendanceDate)
        {
            var currentUser = await _userManager.GetUserAsync(User);

            if (currentUser == null || !currentUser.IsActive)
                return Forbid();

            var managementMembership =
                await GetManagementMembershipAsync(schoolId, currentUser.Id);

            if (managementMembership == null)
                return Forbid();

            var selectedDate = (attendanceDate ?? DateTime.Today).Date;

            var staffMemberships = await _context.SchoolMemberships
                .AsNoTracking()
                .Include(m => m.User)
                .Where(m =>
                    m.SchoolId == schoolId &&
                    m.IsActive &&
                    m.User.IsActive &&
                    StaffRoles.Contains(m.Role))
                .OrderBy(m => m.User.FullName)
                .ToListAsync();

            var attendanceRecords = await _context.StaffAttendances
                .AsNoTracking()
                .Where(a =>
                    a.SchoolId == schoolId &&
                    a.AttendanceDate == selectedDate)
                .ToListAsync();

            var model = new StaffAttendanceViewModel
            {
                SchoolId = schoolId,
                SchoolName = managementMembership.School.Name,
                AttendanceDate = selectedDate,

                StaffMembers = staffMemberships.Select(m =>
                {
                    var record = attendanceRecords.FirstOrDefault(a =>
                        a.StaffUserId == m.UserId);

                    return new StaffAttendanceRowViewModel
                    {
                        UserId = m.UserId,
                        FullName = m.User.FullName,
                        Email = m.User.Email ?? string.Empty,
                        Status = record?.Status ?? "Present",
                        Remarks = record?.Remarks
                    };
                }).ToList()
            };

            return View(model);
        }

        // ATTENDANCE HISTORY
        [HttpGet]
        public async Task<IActionResult> History(
            Guid schoolId,
            DateTime? fromDate,
            DateTime? toDate)
        {
            var currentUser = await _userManager.GetUserAsync(User);

            if (currentUser == null || !currentUser.IsActive)
                return Forbid();

            var managementMembership =
                await GetManagementMembershipAsync(schoolId, currentUser.Id);

            if (managementMembership == null)
                return Forbid();

            if (fromDate.HasValue && toDate.HasValue &&
                fromDate.Value.Date > toDate.Value.Date)
            {
                TempData["Error"] =
                    "From date cannot be after To date.";

                return RedirectToAction(nameof(History),
                    new { schoolId });
            }

            var query = _context.StaffAttendances
                .AsNoTracking()
                .Include(a => a.StaffUser)
                .Where(a => a.SchoolId == schoolId);

            if (fromDate.HasValue)
            {
                var startDate = fromDate.Value.Date;

                query = query.Where(a =>
                    a.AttendanceDate >= startDate);
            }

            if (toDate.HasValue)
            {
                var endDate = toDate.Value.Date;

                query = query.Where(a =>
                    a.AttendanceDate <= endDate);
            }

            var attendanceRecords = await query
                .OrderByDescending(a => a.AttendanceDate)
                .ThenBy(a => a.StaffUser.FullName)
                .ToListAsync();

            var model = new StaffAttendanceHistoryViewModel
            {
                SchoolId = schoolId,
                SchoolName = managementMembership.School.Name,

                FromDate = fromDate?.Date,
                ToDate = toDate?.Date,

                TotalRecords = attendanceRecords.Count,

                PresentCount = attendanceRecords.Count(a =>
                    a.Status == "Present"),

                AbsentCount = attendanceRecords.Count(a =>
                    a.Status == "Absent"),

                LateCount = attendanceRecords.Count(a =>
                    a.Status == "Late"),

                HalfDayCount = attendanceRecords.Count(a =>
                    a.Status == "Half Day"),

                Records = attendanceRecords.Select(a =>
                    new StaffAttendanceHistoryRowViewModel
                    {
                        StaffName = a.StaffUser.FullName,
                        Email = a.StaffUser.Email ?? string.Empty,
                        AttendanceDate = a.AttendanceDate,
                        Status = a.Status,
                        Remarks = a.Remarks
                    }).ToList()
            };

            return View(model);
        }

        // MONTHLY ATTENDANCE REPORT
        [HttpGet]
        public async Task<IActionResult> MonthlyReport(
            Guid schoolId,
            DateTime? month)
        {
            var currentUser = await _userManager.GetUserAsync(User);

            if (currentUser == null || !currentUser.IsActive)
                return Forbid();

            var managementMembership =
                await GetManagementMembershipAsync(schoolId, currentUser.Id);

            if (managementMembership == null)
                return Forbid();

            var selectedMonth = month.HasValue
                ? new DateTime(month.Value.Year, month.Value.Month, 1)
                : new DateTime(
                    DateTime.Today.Year,
                    DateTime.Today.Month,
                    1);

            var nextMonth = selectedMonth.AddMonths(1);

            var staffMemberships = await _context.SchoolMemberships
                .AsNoTracking()
                .Include(m => m.User)
                .Where(m =>
                    m.SchoolId == schoolId &&
                    m.IsActive &&
                    m.User.IsActive &&
                    StaffRoles.Contains(m.Role))
                .OrderBy(m => m.User.FullName)
                .ToListAsync();

            var attendanceRecords = await _context.StaffAttendances
                .AsNoTracking()
                .Where(a =>
                    a.SchoolId == schoolId &&
                    a.AttendanceDate >= selectedMonth &&
                    a.AttendanceDate < nextMonth)
                .ToListAsync();

            var rows = staffMemberships.Select(m =>
            {
                var records = attendanceRecords
                    .Where(a => a.StaffUserId == m.UserId)
                    .ToList();

                return new StaffMonthlyAttendanceRowViewModel
                {
                    UserId = m.UserId,
                    StaffName = m.User.FullName,
                    Email = m.User.Email ?? string.Empty,

                    TotalDays = records.Count,

                    PresentDays = records.Count(a =>
                        a.Status == "Present"),

                    AbsentDays = records.Count(a =>
                        a.Status == "Absent"),

                    LateDays = records.Count(a =>
                        a.Status == "Late"),

                    HalfDays = records.Count(a =>
                        a.Status == "Half Day")
                };
            }).ToList();

            var model = new StaffMonthlyAttendanceReportViewModel
            {
                SchoolId = schoolId,
                SchoolName = managementMembership.School.Name,
                SelectedMonth = selectedMonth,

                TotalStaff = rows.Count,

                TotalPresent = rows.Sum(r => r.PresentDays),
                TotalAbsent = rows.Sum(r => r.AbsentDays),
                TotalLate = rows.Sum(r => r.LateDays),
                TotalHalfDay = rows.Sum(r => r.HalfDays),

                StaffMembers = rows
            };

            return View(model);
        }

        // SAVE ATTENDANCE
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Save(
            StaffAttendanceViewModel model)
        {
            var currentUser = await _userManager.GetUserAsync(User);

            if (currentUser == null || !currentUser.IsActive)
                return Forbid();

            var managementMembership =
                await GetManagementMembershipAsync(
                    model.SchoolId, currentUser.Id);

            if (managementMembership == null)
                return Forbid();

            var attendanceDate = model.AttendanceDate.Date;

            if (attendanceDate > DateTime.Today)
            {
                TempData["Error"] =
                    "Future attendance cannot be marked.";

                return RedirectToAction(nameof(Index),
                    new
                    {
                        schoolId = model.SchoolId,
                        attendanceDate
                    });
            }

            if (model.StaffMembers == null ||
                !model.StaffMembers.Any())
            {
                TempData["Error"] =
                    "No staff members were submitted.";

                return RedirectToAction(nameof(Index),
                    new
                    {
                        schoolId = model.SchoolId,
                        attendanceDate
                    });
            }

            var activeStaffIds = await _context.SchoolMemberships
                .Where(m =>
                    m.SchoolId == model.SchoolId &&
                    m.IsActive &&
                    m.User.IsActive &&
                    StaffRoles.Contains(m.Role))
                .Select(m => m.UserId)
                .ToListAsync();

            var submittedIds = model.StaffMembers
                .Select(s => s.UserId)
                .ToList();

            if (submittedIds.Count != submittedIds.Distinct().Count() ||
                submittedIds.Any(id => !activeStaffIds.Contains(id)))
            {
                return BadRequest(
                    "Invalid staff attendance submission.");
            }

            foreach (var staff in model.StaffMembers)
            {
                if (!AttendanceStatuses.Contains(staff.Status))
                {
                    ModelState.AddModelError(
                        string.Empty,
                        "One or more attendance statuses are invalid.");

                    return BadRequest(ModelState);
                }
            }

            var existingRecords = await _context.StaffAttendances
                .Where(a =>
                    a.SchoolId == model.SchoolId &&
                    a.AttendanceDate == attendanceDate)
                .ToListAsync();

            foreach (var staff in model.StaffMembers)
            {
                var record = existingRecords.FirstOrDefault(a =>
                    a.StaffUserId == staff.UserId);

                if (record == null)
                {
                    record = new StaffAttendance
                    {
                        SchoolId = model.SchoolId,
                        StaffUserId = staff.UserId,
                        AttendanceDate = attendanceDate,
                        MarkedByUserId = currentUser.Id
                    };

                    _context.StaffAttendances.Add(record);
                }

                record.Status = staff.Status;

                record.Remarks =
                    string.IsNullOrWhiteSpace(staff.Remarks)
                        ? null
                        : staff.Remarks.Trim();
            }

            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Staff attendance saved successfully.";

            return RedirectToAction(nameof(Index),
                new
                {
                    schoolId = model.SchoolId,
                    attendanceDate
                });
        }

        // CHECK SCHOOL MANAGEMENT ACCESS
        private async Task<SchoolMembership?>
            GetManagementMembershipAsync(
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
    }
}
