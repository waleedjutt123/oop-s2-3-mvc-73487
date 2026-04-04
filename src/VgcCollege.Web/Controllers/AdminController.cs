using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VgcCollege.Web.Data;
using VgcCollege.Web.Models.Domain;
using VgcCollege.Web.Models.Security;
using VgcCollege.Web.Models.ViewModels;
using VgcCollege.Web.Services;

namespace VgcCollege.Web.Controllers;

[Authorize(Roles = RoleNames.Administrator)]
public class AdminController(
    ApplicationDbContext context,
    EnrolmentService enrolmentService,
    UserManager<AppUser> userManager) : Controller
{
    public async Task<IActionResult> Index()
    {
        var vm = new AdminDashboardViewModel
        {
            Branches = await context.Branches.AsNoTracking().OrderBy(b => b.Name).ToListAsync(),
            Courses = await context.Courses.AsNoTracking().Include(c => c.Branch).OrderBy(c => c.Name).ToListAsync(),
            Enrolments = await context.CourseEnrolments.AsNoTracking()
                .Include(e => e.StudentProfile)
                .Include(e => e.Course)
                .OrderByDescending(e => e.EnrolDate)
                .Take(50)
                .ToListAsync(),
            Exams = await context.Exams.AsNoTracking().Include(e => e.Course).OrderBy(e => e.Date).ToListAsync(),
            Students = await context.StudentProfiles.AsNoTracking().OrderBy(s => s.Name).ToListAsync(),
            FacultyMembers = await context.FacultyProfiles.AsNoTracking().OrderBy(f => f.Name).ToListAsync(),
            StaffAssignments = await context.FacultyCourseAssignments.AsNoTracking()
                .Include(a => a.FacultyProfile)
                .Include(a => a.Course)
                .OrderBy(a => a.FacultyProfile!.Name)
                .ThenBy(a => a.Course!.Name)
                .ToListAsync(),
            RecentAttendance = await context.AttendanceRecords.AsNoTracking()
                .Include(a => a.CourseEnrolment!)
                .ThenInclude(e => e!.StudentProfile)
                .Include(a => a.CourseEnrolment!)
                .ThenInclude(e => e!.Course)
                .OrderByDescending(a => a.SessionDate)
                .Take(40)
                .ToListAsync(),
            StudentCount = await context.StudentProfiles.CountAsync(),
            FacultyCount = await context.FacultyProfiles.CountAsync(),
            TotalEnrolmentCount = await context.CourseEnrolments.CountAsync()
        };
        return View(vm);
    }

    public IActionResult CreateBranch() => View(new Branch());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateBranch(Branch model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        context.Branches.Add(model);
        await context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> CreateCourse()
    {
        return View(await BuildCourseVmAsync(new CreateCourseViewModel()));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateCourse(CreateCourseViewModel model)
    {
        if (model.EndDate < model.StartDate)
        {
            ModelState.AddModelError(nameof(model.EndDate), "End date must be after start date.");
        }

        if (!ModelState.IsValid)
        {
            return View(await BuildCourseVmAsync(model));
        }

        context.Courses.Add(new Course
        {
            Name = model.Name,
            BranchId = model.BranchId,
            StartDate = model.StartDate,
            EndDate = model.EndDate
        });
        await context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> EnrolStudent()
    {
        return View(await BuildEnrolVmAsync(new EnrolStudentViewModel()));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EnrolStudent(EnrolStudentViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(await BuildEnrolVmAsync(model));
        }

        var result = await enrolmentService.EnrolStudentAsync(model.StudentProfileId, model.CourseId);
        if (!result.IsSuccess)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            return View(await BuildEnrolVmAsync(model));
        }

        return RedirectToAction(nameof(Index));
    }

    public IActionResult CreateStudent()
    {
        return View(new CreateStudentViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateStudent(CreateStudentViewModel model)
    {
        if (await context.StudentProfiles.AnyAsync(s => s.StudentNumber == model.StudentNumber))
        {
            ModelState.AddModelError(nameof(model.StudentNumber), "Student number already exists.");
        }

        if (await userManager.FindByEmailAsync(model.Email) is not null)
        {
            ModelState.AddModelError(nameof(model.Email), "Email is already in use.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = new AppUser
        {
            UserName = model.Email,
            Email = model.Email,
            EmailConfirmed = true
        };

        var createResult = await userManager.CreateAsync(user, model.Password);
        if (!createResult.Succeeded)
        {
            foreach (var error in createResult.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
            return View(model);
        }

        await userManager.AddToRoleAsync(user, RoleNames.Student);

        context.StudentProfiles.Add(new StudentProfile
        {
            IdentityUserId = user.Id,
            Name = model.Name,
            Email = model.Email,
            Phone = model.Phone,
            Address = model.Address,
            DOB = model.DOB,
            StudentNumber = model.StudentNumber
        });
        await context.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> AssignFaculty()
    {
        return View(await BuildFacultyVmAsync(new FacultyAssignmentViewModel()));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignFaculty(FacultyAssignmentViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(await BuildFacultyVmAsync(model));
        }

        var exists = await context.FacultyCourseAssignments
            .AnyAsync(a => a.FacultyProfileId == model.FacultyProfileId && a.CourseId == model.CourseId);
        if (!exists)
        {
            context.FacultyCourseAssignments.Add(new FacultyCourseAssignment
            {
                FacultyProfileId = model.FacultyProfileId,
                CourseId = model.CourseId,
                IsTutor = model.IsTutor
            });
            await context.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> AddAttendance()
    {
        return View(await BuildAttendanceVmAsync(new AttendanceEntryViewModel { WeekNumber = 1 }));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddAttendance(AttendanceEntryViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(await BuildAttendanceVmAsync(model));
        }

        var exists = await context.AttendanceRecords
            .AnyAsync(a => a.CourseEnrolmentId == model.CourseEnrolmentId && a.WeekNumber == model.WeekNumber);
        if (exists)
        {
            ModelState.AddModelError(string.Empty, "Attendance already exists for this week.");
            return View(await BuildAttendanceVmAsync(model));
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

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleExamRelease(int examId)
    {
        var exam = await context.Exams.FindAsync(examId);
        if (exam is null)
        {
            return NotFound();
        }

        exam.ResultsReleased = !exam.ResultsReleased;
        await context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> EditBranch(int id)
    {
        var branch = await context.Branches.FindAsync(id);
        return branch is null ? NotFound() : View(branch);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditBranch(int id, Branch model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        context.Branches.Update(model);
        await context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> EditCourse(int id)
    {
        var course = await context.Courses.FindAsync(id);
        if (course is null)
        {
            return NotFound();
        }

        var vm = new EditCourseViewModel
        {
            Id = course.Id,
            Name = course.Name,
            BranchId = course.BranchId,
            StartDate = course.StartDate,
            EndDate = course.EndDate
        };
        return View(await BuildEditCourseVmAsync(vm));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditCourse(EditCourseViewModel model)
    {
        if (model.EndDate < model.StartDate)
        {
            ModelState.AddModelError(nameof(model.EndDate), "End date must be after start date.");
        }

        if (!ModelState.IsValid)
        {
            return View(await BuildEditCourseVmAsync(model));
        }

        var course = await context.Courses.FindAsync(model.Id);
        if (course is null)
        {
            return NotFound();
        }

        course.Name = model.Name;
        course.BranchId = model.BranchId;
        course.StartDate = model.StartDate;
        course.EndDate = model.EndDate;
        await context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    public IActionResult CreateFaculty()
    {
        return View(new CreateFacultyViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateFaculty(CreateFacultyViewModel model)
    {
        if (await userManager.FindByEmailAsync(model.Email) is not null)
        {
            ModelState.AddModelError(nameof(model.Email), "Email is already in use.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = new AppUser
        {
            UserName = model.Email,
            Email = model.Email,
            EmailConfirmed = true
        };

        var createResult = await userManager.CreateAsync(user, model.Password);
        if (!createResult.Succeeded)
        {
            foreach (var error in createResult.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
            return View(model);
        }

        await userManager.AddToRoleAsync(user, RoleNames.Faculty);

        context.FacultyProfiles.Add(new FacultyProfile
        {
            IdentityUserId = user.Id,
            Name = model.Name,
            Email = model.Email,
            Phone = model.Phone
        });
        await context.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> ManageModules(int courseId)
    {
        var course = await context.Courses.AsNoTracking().FirstOrDefaultAsync(c => c.Id == courseId);
        if (course is null)
        {
            return NotFound();
        }

        var modules = await context.CourseModules
            .AsNoTracking()
            .Where(m => m.CourseId == courseId)
            .OrderBy(m => m.Title)
            .ToListAsync();

        ViewBag.CourseId = courseId;
        ViewBag.CourseName = course.Name;
        ViewBag.Assignments = await context.Assignments.AsNoTracking()
            .Where(a => a.CourseId == courseId)
            .OrderBy(a => a.Title)
            .ToListAsync();
        ViewBag.Exams = await context.Exams.AsNoTracking()
            .Where(e => e.CourseId == courseId)
            .OrderBy(e => e.Date)
            .ToListAsync();
        return View(modules);
    }

    public IActionResult CreateModule(int courseId)
    {
        return View(new CourseModuleViewModel
        {
            CourseId = courseId,
            Title = string.Empty,
            Description = string.Empty,
            CreditHours = 5
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateModule(CourseModuleViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var courseExists = await context.Courses.AnyAsync(c => c.Id == model.CourseId);
        if (!courseExists)
        {
            return NotFound();
        }

        context.CourseModules.Add(new CourseModule
        {
            CourseId = model.CourseId,
            Title = model.Title,
            Description = model.Description,
            CreditHours = model.CreditHours
        });
        await context.SaveChangesAsync();
        return RedirectToAction(nameof(ManageModules), new { courseId = model.CourseId });
    }

    public async Task<IActionResult> EditModule(int id)
    {
        var module = await context.CourseModules.FindAsync(id);
        if (module is null)
        {
            return NotFound();
        }

        var course = await context.Courses.AsNoTracking().FirstAsync(c => c.Id == module.CourseId);
        return View(new CourseModuleViewModel
        {
            Id = module.Id,
            CourseId = module.CourseId,
            CourseName = course.Name,
            Title = module.Title,
            Description = module.Description,
            CreditHours = module.CreditHours
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditModule(CourseModuleViewModel model)
    {
        if (!ModelState.IsValid)
        {
            var course = await context.Courses.AsNoTracking().FirstOrDefaultAsync(c => c.Id == model.CourseId);
            model.CourseName = course?.Name ?? "";
            return View(model);
        }

        var module = await context.CourseModules.FindAsync(model.Id);
        if (module is null)
        {
            return NotFound();
        }

        module.Title = model.Title;
        module.Description = model.Description;
        module.CreditHours = model.CreditHours;
        await context.SaveChangesAsync();
        return RedirectToAction(nameof(ManageModules), new { courseId = module.CourseId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteModule(int id)
    {
        var module = await context.CourseModules.FindAsync(id);
        if (module is null)
        {
            return NotFound();
        }

        var courseId = module.CourseId;
        context.CourseModules.Remove(module);
        await context.SaveChangesAsync();
        return RedirectToAction(nameof(ManageModules), new { courseId });
    }

    public async Task<IActionResult> ManageTimetable(int courseId)
    {
        var course = await context.Courses.AsNoTracking().FirstOrDefaultAsync(c => c.Id == courseId);
        if (course is null)
        {
            return NotFound();
        }

        var slots = await context.CourseTimetableSlots
            .AsNoTracking()
            .Where(t => t.CourseId == courseId)
            .OrderBy(t => t.DayOfWeek)
            .ThenBy(t => t.StartTime)
            .ToListAsync();

        ViewBag.CourseId = courseId;
        ViewBag.CourseName = course.Name;
        return View(slots);
    }

    public async Task<IActionResult> CreateTimetableSlot(int courseId)
    {
        var course = await context.Courses.AsNoTracking().FirstOrDefaultAsync(c => c.Id == courseId);
        if (course is null)
        {
            return NotFound();
        }

        return View(new CourseTimetableSlotViewModel
        {
            CourseId = courseId,
            CourseName = course.Name,
            DayOfWeek = 1,
            StartTime = new TimeOnly(9, 0),
            EndTime = new TimeOnly(11, 0),
            Label = "Session"
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateTimetableSlot(CourseTimetableSlotViewModel model)
    {
        if (model.EndTime <= model.StartTime)
        {
            ModelState.AddModelError(nameof(model.EndTime), "End time must be after start time.");
        }

        if (!ModelState.IsValid)
        {
            var c = await context.Courses.AsNoTracking().FirstOrDefaultAsync(x => x.Id == model.CourseId);
            model.CourseName = c?.Name ?? "";
            return View(model);
        }

        if (!await context.Courses.AnyAsync(c => c.Id == model.CourseId))
        {
            return NotFound();
        }

        context.CourseTimetableSlots.Add(new CourseTimetableSlot
        {
            CourseId = model.CourseId,
            DayOfWeek = model.DayOfWeek,
            StartTime = model.StartTime,
            EndTime = model.EndTime,
            Room = model.Room,
            Label = model.Label
        });
        await context.SaveChangesAsync();
        return RedirectToAction(nameof(ManageTimetable), new { courseId = model.CourseId });
    }

    public async Task<IActionResult> EditTimetableSlot(int id)
    {
        var slot = await context.CourseTimetableSlots.FindAsync(id);
        if (slot is null)
        {
            return NotFound();
        }

        var course = await context.Courses.AsNoTracking().FirstAsync(c => c.Id == slot.CourseId);
        return View(new CourseTimetableSlotViewModel
        {
            Id = slot.Id,
            CourseId = slot.CourseId,
            CourseName = course.Name,
            DayOfWeek = slot.DayOfWeek,
            StartTime = slot.StartTime,
            EndTime = slot.EndTime,
            Room = slot.Room,
            Label = slot.Label
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditTimetableSlot(CourseTimetableSlotViewModel model)
    {
        if (model.EndTime <= model.StartTime)
        {
            ModelState.AddModelError(nameof(model.EndTime), "End time must be after start time.");
        }

        if (!ModelState.IsValid)
        {
            var c = await context.Courses.AsNoTracking().FirstOrDefaultAsync(x => x.Id == model.CourseId);
            model.CourseName = c?.Name ?? "";
            return View(model);
        }

        var slot = await context.CourseTimetableSlots.FindAsync(model.Id);
        if (slot is null)
        {
            return NotFound();
        }

        slot.DayOfWeek = model.DayOfWeek;
        slot.StartTime = model.StartTime;
        slot.EndTime = model.EndTime;
        slot.Room = model.Room;
        slot.Label = model.Label;
        await context.SaveChangesAsync();
        return RedirectToAction(nameof(ManageTimetable), new { courseId = slot.CourseId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteTimetableSlot(int id)
    {
        var slot = await context.CourseTimetableSlots.FindAsync(id);
        if (slot is null)
        {
            return NotFound();
        }

        var courseId = slot.CourseId;
        context.CourseTimetableSlots.Remove(slot);
        await context.SaveChangesAsync();
        return RedirectToAction(nameof(ManageTimetable), new { courseId });
    }

    public async Task<IActionResult> CreateAssignment(int courseId)
    {
        var course = await context.Courses.AsNoTracking().FirstOrDefaultAsync(c => c.Id == courseId);
        if (course is null)
        {
            return NotFound();
        }

        return View(new CreateAssignmentAdminViewModel
        {
            CourseId = courseId,
            CourseName = course.Name,
            DueDate = DateOnly.FromDateTime(DateTime.Today).AddMonths(1)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateAssignment(CreateAssignmentAdminViewModel model)
    {
        var courseExists = await context.Courses.AnyAsync(c => c.Id == model.CourseId);
        if (!courseExists)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            var c = await context.Courses.AsNoTracking().FirstAsync(x => x.Id == model.CourseId);
            model.CourseName = c.Name;
            return View(model);
        }

        context.Assignments.Add(new Assignment
        {
            CourseId = model.CourseId,
            Title = model.Title,
            MaxScore = model.MaxScore,
            DueDate = model.DueDate
        });
        await context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> CreateExam(int courseId)
    {
        var course = await context.Courses.AsNoTracking().FirstOrDefaultAsync(c => c.Id == courseId);
        if (course is null)
        {
            return NotFound();
        }

        return View(new CreateExamAdminViewModel
        {
            CourseId = courseId,
            CourseName = course.Name,
            Date = DateOnly.FromDateTime(DateTime.Today).AddMonths(2),
            ResultsReleased = false
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateExam(CreateExamAdminViewModel model)
    {
        var courseExists = await context.Courses.AnyAsync(c => c.Id == model.CourseId);
        if (!courseExists)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            var c = await context.Courses.AsNoTracking().FirstAsync(x => x.Id == model.CourseId);
            model.CourseName = c.Name;
            return View(model);
        }

        context.Exams.Add(new Exam
        {
            CourseId = model.CourseId,
            Title = model.Title,
            Date = model.Date,
            MaxScore = model.MaxScore,
            ResultsReleased = model.ResultsReleased
        });
        await context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteBranch(int id)
    {
        if (await context.Courses.AnyAsync(c => c.BranchId == id))
        {
            TempData["AdminError"] = "Cannot delete branch while courses still reference it. Delete or move those courses first.";
            return RedirectToAction(nameof(Index));
        }

        var branch = await context.Branches.FindAsync(id);
        if (branch is null)
        {
            return NotFound();
        }

        context.Branches.Remove(branch);
        await context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteCourse(int id)
    {
        var course = await context.Courses.FindAsync(id);
        if (course is null)
        {
            return NotFound();
        }

        var enrolmentIds = await context.CourseEnrolments.Where(e => e.CourseId == id).Select(e => e.Id).ToListAsync();
        await context.AttendanceRecords.Where(a => enrolmentIds.Contains(a.CourseEnrolmentId)).ExecuteDeleteAsync();
        await context.CourseEnrolments.Where(e => e.CourseId == id).ExecuteDeleteAsync();
        await context.FacultyCourseAssignments.Where(a => a.CourseId == id).ExecuteDeleteAsync();

        var assignmentIds = await context.Assignments.Where(a => a.CourseId == id).Select(a => a.Id).ToListAsync();
        await context.AssignmentResults.Where(r => assignmentIds.Contains(r.AssignmentId)).ExecuteDeleteAsync();
        await context.Assignments.Where(a => a.CourseId == id).ExecuteDeleteAsync();

        var examIds = await context.Exams.Where(e => e.CourseId == id).Select(e => e.Id).ToListAsync();
        await context.ExamResults.Where(r => examIds.Contains(r.ExamId)).ExecuteDeleteAsync();
        await context.Exams.Where(e => e.CourseId == id).ExecuteDeleteAsync();

        await context.CourseTimetableSlots.Where(t => t.CourseId == id).ExecuteDeleteAsync();
        await context.CourseModules.Where(m => m.CourseId == id).ExecuteDeleteAsync();
        context.Courses.Remove(course);
        await context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteEnrolment(int id)
    {
        var enrolment = await context.CourseEnrolments.FindAsync(id);
        if (enrolment is null)
        {
            return NotFound();
        }

        await context.AttendanceRecords.Where(a => a.CourseEnrolmentId == id).ExecuteDeleteAsync();
        context.CourseEnrolments.Remove(enrolment);
        await context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteStudent(int id)
    {
        var profile = await context.StudentProfiles.FirstOrDefaultAsync(s => s.Id == id);
        if (profile is null)
        {
            return NotFound();
        }

        var enrolmentIds = await context.CourseEnrolments.Where(e => e.StudentProfileId == id).Select(e => e.Id).ToListAsync();
        await context.AttendanceRecords.Where(a => enrolmentIds.Contains(a.CourseEnrolmentId)).ExecuteDeleteAsync();
        await context.CourseEnrolments.Where(e => e.StudentProfileId == id).ExecuteDeleteAsync();
        await context.AssignmentResults.Where(r => r.StudentProfileId == id).ExecuteDeleteAsync();
        await context.ExamResults.Where(r => r.StudentProfileId == id).ExecuteDeleteAsync();

        var identityUserId = profile.IdentityUserId;
        context.StudentProfiles.Remove(profile);
        await context.SaveChangesAsync();

        var user = await userManager.FindByIdAsync(identityUserId);
        if (user is not null)
        {
            await userManager.DeleteAsync(user);
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteFaculty(int id)
    {
        var faculty = await context.FacultyProfiles.FirstOrDefaultAsync(f => f.Id == id);
        if (faculty is null)
        {
            return NotFound();
        }

        await context.FacultyCourseAssignments.Where(a => a.FacultyProfileId == id).ExecuteDeleteAsync();

        var identityUserId = faculty.IdentityUserId;
        context.FacultyProfiles.Remove(faculty);
        await context.SaveChangesAsync();

        var user = await userManager.FindByIdAsync(identityUserId);
        if (user is not null)
        {
            await userManager.DeleteAsync(user);
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteStaffAssignment(int id)
    {
        var row = await context.FacultyCourseAssignments.FindAsync(id);
        if (row is null)
        {
            return NotFound();
        }

        context.FacultyCourseAssignments.Remove(row);
        await context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAttendanceRecord(int id)
    {
        var row = await context.AttendanceRecords.FindAsync(id);
        if (row is null)
        {
            return NotFound();
        }

        context.AttendanceRecords.Remove(row);
        await context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteExam(int id, int? redirectToCourseId = null)
    {
        var exam = await context.Exams.FindAsync(id);
        if (exam is null)
        {
            return NotFound();
        }

        await context.ExamResults.Where(r => r.ExamId == id).ExecuteDeleteAsync();
        context.Exams.Remove(exam);
        await context.SaveChangesAsync();
        if (redirectToCourseId.HasValue)
        {
            return RedirectToAction(nameof(ManageModules), new { courseId = redirectToCourseId.Value });
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAssignment(int id, int? redirectToCourseId = null)
    {
        var assignment = await context.Assignments.FindAsync(id);
        if (assignment is null)
        {
            return NotFound();
        }

        await context.AssignmentResults.Where(r => r.AssignmentId == id).ExecuteDeleteAsync();
        context.Assignments.Remove(assignment);
        await context.SaveChangesAsync();
        if (redirectToCourseId.HasValue)
        {
            return RedirectToAction(nameof(ManageModules), new { courseId = redirectToCourseId.Value });
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task<CreateCourseViewModel> BuildCourseVmAsync(CreateCourseViewModel vm)
    {
        vm.Branches = await context.Branches
            .AsNoTracking()
            .OrderBy(b => b.Name)
            .Select(b => new SelectListItem(b.Name, b.Id.ToString()))
            .ToListAsync();
        return vm;
    }

    private async Task<EnrolStudentViewModel> BuildEnrolVmAsync(EnrolStudentViewModel vm)
    {
        vm.Students = await context.StudentProfiles
            .AsNoTracking()
            .OrderBy(s => s.Name)
            .Select(s => new SelectListItem($"{s.Name} ({s.StudentNumber})", s.Id.ToString()))
            .ToListAsync();
        vm.Courses = await context.Courses
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new SelectListItem(c.Name, c.Id.ToString()))
            .ToListAsync();
        return vm;
    }

    private async Task<FacultyAssignmentViewModel> BuildFacultyVmAsync(FacultyAssignmentViewModel vm)
    {
        vm.Faculty = await context.FacultyProfiles
            .AsNoTracking()
            .OrderBy(f => f.Name)
            .Select(f => new SelectListItem(f.Name, f.Id.ToString()))
            .ToListAsync();
        vm.Courses = await context.Courses
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new SelectListItem(c.Name, c.Id.ToString()))
            .ToListAsync();
        return vm;
    }

    private async Task<AttendanceEntryViewModel> BuildAttendanceVmAsync(AttendanceEntryViewModel vm)
    {
        vm.Enrolments = await context.CourseEnrolments
            .AsNoTracking()
            .Include(e => e.Course)
            .Include(e => e.StudentProfile)
            .OrderBy(e => e.Course!.Name)
            .Select(e => new SelectListItem($"{e.Course!.Name} - {e.StudentProfile!.Name}", e.Id.ToString()))
            .ToListAsync();
        return vm;
    }

    private async Task<EditCourseViewModel> BuildEditCourseVmAsync(EditCourseViewModel vm)
    {
        vm.Branches = await context.Branches
            .AsNoTracking()
            .OrderBy(b => b.Name)
            .Select(b => new SelectListItem(b.Name, b.Id.ToString()))
            .ToListAsync();
        return vm;
    }
}
