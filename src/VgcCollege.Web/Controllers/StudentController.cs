using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VgcCollege.Web.Data;
using VgcCollege.Web.Models.Security;
using VgcCollege.Web.Models.ViewModels;
using VgcCollege.Web.Services;

namespace VgcCollege.Web.Controllers;

[Authorize(Roles = RoleNames.Student)]
public class StudentController(ApplicationDbContext context, ResultVisibilityService resultVisibilityService) : Controller
{
    public async Task<IActionResult> Profile()
    {
        var profile = await GetCurrentProfileAsync();
        return profile is null ? NotFound() : View(profile);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Profile(Models.Domain.StudentProfile model)
    {
        var existing = await GetCurrentProfileAsync();
        if (existing is null || existing.Id != model.Id)
        {
            return Forbid();
        }

        if (!ModelState.IsValid)
        {
            model.IdentityUserId = existing.IdentityUserId;
            return View(model);
        }

        existing.Name = model.Name;
        existing.Phone = model.Phone;
        existing.Address = model.Address;
        existing.DOB = model.DOB;
        await context.SaveChangesAsync();

        ViewData["Message"] = "Profile updated.";
        return View(existing);
    }

    public async Task<IActionResult> Enrolments()
    {
        var profile = await GetCurrentProfileAsync();
        if (profile is null)
        {
            return NotFound();
        }

        var enrolments = await context.CourseEnrolments
            .AsNoTracking()
            .Where(e => e.StudentProfileId == profile.Id)
            .Include(e => e.Course)
            .ThenInclude(c => c!.Branch)
            .ToListAsync();

        var courseIds = enrolments.Select(e => e.CourseId).ToList();
        var slots = await context.CourseTimetableSlots
            .AsNoTracking()
            .Where(s => courseIds.Contains(s.CourseId))
            .OrderBy(s => s.DayOfWeek)
            .ThenBy(s => s.StartTime)
            .ToListAsync();

        return View(new StudentEnrolmentsViewModel { Enrolments = enrolments, TimetableSlots = slots });
    }

    public async Task<IActionResult> Assignments()
    {
        var profile = await GetCurrentProfileAsync();
        if (profile is null)
        {
            return NotFound();
        }

        var assignmentResults = await context.AssignmentResults
            .AsNoTracking()
            .Where(r => r.StudentProfileId == profile.Id)
            .Include(r => r.Assignment)
            .ThenInclude(a => a!.Course)
            .ToListAsync();

        return View(assignmentResults);
    }

    public async Task<IActionResult> Exams()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var rows = await resultVisibilityService.GetExamStatusRowsForStudentAsync(userId);
        return View(rows);
    }

    public async Task<IActionResult> Attendance()
    {
        var profile = await GetCurrentProfileAsync();
        if (profile is null)
        {
            return NotFound();
        }

        var enrolmentIds = await context.CourseEnrolments
            .AsNoTracking()
            .Where(e => e.StudentProfileId == profile.Id)
            .Select(e => e.Id)
            .ToListAsync();

        var records = await context.AttendanceRecords
            .AsNoTracking()
            .Where(a => enrolmentIds.Contains(a.CourseEnrolmentId))
            .Include(a => a.CourseEnrolment)
            .ThenInclude(e => e!.Course)
            .OrderByDescending(a => a.SessionDate)
            .ToListAsync();

        return View(records);
    }

    private async Task<Models.Domain.StudentProfile?> GetCurrentProfileAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        return await context.StudentProfiles.FirstOrDefaultAsync(s => s.IdentityUserId == userId);
    }
}
