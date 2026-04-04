using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VgcCollege.Web.Data;
using VgcCollege.Web.Models.Domain;
using VgcCollege.Web.Models.Security;
using VgcCollege.Web.Models.ViewModels;
using VgcCollege.Web.Services;

namespace VgcCollege.Web.Controllers;

[Authorize(Roles = RoleNames.Faculty)]
public class FacultyController(ApplicationDbContext context, FacultyAccessService facultyAccessService) : Controller
{
    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var students = await facultyAccessService.GetStudentsForFacultyAsync(userId);
        var contactStudents = await facultyAccessService.GetStudentsForTutorContactAsync(userId);
        var courseIds = await context.FacultyProfiles
            .Where(f => f.IdentityUserId == userId)
            .Join(context.FacultyCourseAssignments, f => f.Id, a => a.FacultyProfileId, (_, a) => a.CourseId)
            .ToListAsync();

        var courses = await context.Courses.AsNoTracking().Where(c => courseIds.Contains(c.Id)).ToListAsync();
        var slots = await context.CourseTimetableSlots
            .AsNoTracking()
            .Where(s => courseIds.Contains(s.CourseId))
            .Include(s => s.Course)
            .OrderBy(s => s.DayOfWeek)
            .ThenBy(s => s.StartTime)
            .ToListAsync();

        return View(new FacultyDashboardViewModel
        {
            Courses = courses,
            Students = students,
            ContactStudents = contactStudents,
            TimetableSlots = slots
        });
    }

    public async Task<IActionResult> EditAssignmentResult(int courseId)
    {
        if (!await CanAccessCourse(courseId))
        {
            return Forbid();
        }

        return View(await BuildAssignmentVmAsync(new AssignmentResultEditViewModel { CourseId = courseId }));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditAssignmentResult(AssignmentResultEditViewModel model)
    {
        if (!await CanAccessCourse(model.CourseId))
        {
            return Forbid();
        }

        var assignment = await context.Assignments.FindAsync(model.AssignmentId);
        if (assignment is null)
        {
            ModelState.AddModelError(string.Empty, "Assignment not found.");
        }
        else if (assignment.CourseId != model.CourseId)
        {
            ModelState.AddModelError(string.Empty, "Assignment does not belong to this course.");
        }
        else if (model.Score > assignment.MaxScore)
        {
            ModelState.AddModelError(nameof(model.Score), "Score cannot exceed max score.");
        }

        if (!ModelState.IsValid)
        {
            return View(await BuildAssignmentVmAsync(model));
        }

        var entity = await context.AssignmentResults
            .FirstOrDefaultAsync(x => x.AssignmentId == model.AssignmentId && x.StudentProfileId == model.StudentProfileId);
        if (entity is null)
        {
            context.AssignmentResults.Add(new AssignmentResult
            {
                AssignmentId = model.AssignmentId,
                StudentProfileId = model.StudentProfileId,
                Score = model.Score,
                Feedback = model.Feedback
            });
        }
        else
        {
            entity.Score = model.Score;
            entity.Feedback = model.Feedback;
        }

        await context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> EditExamResult(int courseId)
    {
        if (!await CanAccessCourse(courseId))
        {
            return Forbid();
        }

        return View(await BuildExamVmAsync(new ExamResultEditViewModel { CourseId = courseId }));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditExamResult(ExamResultEditViewModel model)
    {
        if (!await CanAccessCourse(model.CourseId))
        {
            return Forbid();
        }

        var exam = await context.Exams.FindAsync(model.ExamId);
        if (exam is null)
        {
            ModelState.AddModelError(string.Empty, "Exam not found.");
        }
        else if (exam.CourseId != model.CourseId)
        {
            ModelState.AddModelError(string.Empty, "Exam does not belong to this course.");
        }
        else if (model.Score > exam.MaxScore)
        {
            ModelState.AddModelError(nameof(model.Score), "Score cannot exceed max score.");
        }

        if (!ModelState.IsValid)
        {
            return View(await BuildExamVmAsync(model));
        }

        var grade = GradeService.CalculateGrade(model.Score, exam!.MaxScore);
        var entity = await context.ExamResults
            .FirstOrDefaultAsync(x => x.ExamId == model.ExamId && x.StudentProfileId == model.StudentProfileId);
        if (entity is null)
        {
            context.ExamResults.Add(new ExamResult
            {
                ExamId = model.ExamId,
                StudentProfileId = model.StudentProfileId,
                Score = model.Score,
                Grade = grade
            });
        }
        else
        {
            entity.Score = model.Score;
            entity.Grade = grade;
        }

        await context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> MarkAttendance()
    {
        return View(await BuildFacultyAttendanceVmAsync(new AttendanceEntryViewModel { WeekNumber = 1 }));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAttendance(AttendanceEntryViewModel model)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var enrolment = await context.CourseEnrolments
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == model.CourseEnrolmentId);
        if (enrolment is null)
        {
            return NotFound();
        }

        if (!await facultyAccessService.FacultyCanAccessCourseAsync(userId, enrolment.CourseId))
        {
            return Forbid();
        }

        if (!ModelState.IsValid)
        {
            return View(await BuildFacultyAttendanceVmAsync(model));
        }

        var exists = await context.AttendanceRecords
            .AnyAsync(a => a.CourseEnrolmentId == model.CourseEnrolmentId && a.WeekNumber == model.WeekNumber);
        if (exists)
        {
            ModelState.AddModelError(string.Empty, "Attendance already exists for this week.");
            return View(await BuildFacultyAttendanceVmAsync(model));
        }

        context.AttendanceRecords.Add(new AttendanceRecord
        {
            CourseEnrolmentId = model.CourseEnrolmentId,
            WeekNumber = model.WeekNumber,
            SessionDate = model.SessionDate,
            Present = model.Present
        });
        await context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private async Task<bool> CanAccessCourse(int courseId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        return await facultyAccessService.FacultyCanAccessCourseAsync(userId, courseId);
    }

    private async Task<List<int>> GetStudentIdsForCourse(int courseId)
    {
        return await context.CourseEnrolments
            .AsNoTracking()
            .Where(e => e.CourseId == courseId)
            .Select(e => e.StudentProfileId)
            .Distinct()
            .ToListAsync();
    }

    private async Task<AssignmentResultEditViewModel> BuildAssignmentVmAsync(AssignmentResultEditViewModel vm)
    {
        var studentIds = await GetStudentIdsForCourse(vm.CourseId);
        vm.Assignments = await context.Assignments
            .AsNoTracking()
            .Where(a => a.CourseId == vm.CourseId)
            .OrderBy(a => a.Title)
            .Select(a => new SelectListItem($"{a.Title} (/{a.MaxScore})", a.Id.ToString()))
            .ToListAsync();
        vm.Students = await context.StudentProfiles
            .AsNoTracking()
            .Where(s => studentIds.Contains(s.Id))
            .OrderBy(s => s.Name)
            .Select(s => new SelectListItem($"{s.Name} ({s.StudentNumber})", s.Id.ToString()))
            .ToListAsync();
        return vm;
    }

    private async Task<ExamResultEditViewModel> BuildExamVmAsync(ExamResultEditViewModel vm)
    {
        var studentIds = await GetStudentIdsForCourse(vm.CourseId);
        vm.Exams = await context.Exams
            .AsNoTracking()
            .Where(a => a.CourseId == vm.CourseId)
            .OrderBy(a => a.Date)
            .Select(a => new SelectListItem($"{a.Title} (/{a.MaxScore})", a.Id.ToString()))
            .ToListAsync();
        vm.Students = await context.StudentProfiles
            .AsNoTracking()
            .Where(s => studentIds.Contains(s.Id))
            .OrderBy(s => s.Name)
            .Select(s => new SelectListItem($"{s.Name} ({s.StudentNumber})", s.Id.ToString()))
            .ToListAsync();
        return vm;
    }

    private async Task<AttendanceEntryViewModel> BuildFacultyAttendanceVmAsync(AttendanceEntryViewModel vm)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var faculty = await context.FacultyProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(f => f.IdentityUserId == userId);
        if (faculty is null)
        {
            vm.Enrolments = [];
            return vm;
        }

        var courseIds = await context.FacultyCourseAssignments
            .AsNoTracking()
            .Where(a => a.FacultyProfileId == faculty.Id)
            .Select(a => a.CourseId)
            .ToListAsync();

        vm.Enrolments = await context.CourseEnrolments
            .AsNoTracking()
            .Where(e => courseIds.Contains(e.CourseId))
            .Include(e => e.Course)
            .Include(e => e.StudentProfile)
            .OrderBy(e => e.Course!.Name)
            .Select(e => new SelectListItem($"{e.Course!.Name} - {e.StudentProfile!.Name}", e.Id.ToString()))
            .ToListAsync();
        return vm;
    }
}
