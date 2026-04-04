using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VgcCollege.Web.Models.Domain;
using VgcCollege.Web.Models.Security;

namespace VgcCollege.Web.Data;

public static class DbInitializer
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var scopedServices = scope.ServiceProvider;
        var context = scopedServices.GetRequiredService<ApplicationDbContext>();
        var userManager = scopedServices.GetRequiredService<UserManager<AppUser>>();
        var roleManager = scopedServices.GetRequiredService<RoleManager<IdentityRole>>();

        await context.Database.MigrateAsync();

        await EnsureRolesAsync(roleManager);

        var adminUser = await EnsureUserAsync(userManager, "admin@vgc.ie", "Admin123!", RoleNames.Administrator);
        var facultyUser = await EnsureUserAsync(userManager, "faculty@vgc.ie", "Faculty123!", RoleNames.Faculty);
        var student1User = await EnsureUserAsync(userManager, "student1@vgc.ie", "Student123!", RoleNames.Student);
        var student2User = await EnsureUserAsync(userManager, "student2@vgc.ie", "Student123!", RoleNames.Student);

        if (!context.Branches.Any())
        {
            context.Branches.AddRange(
                new Branch { Name = "Dublin Central", Address = "Main Street, Dublin" },
                new Branch { Name = "Cork Campus", Address = "South Avenue, Cork" },
                new Branch { Name = "Galway Campus", Address = "River Road, Galway" });
            await context.SaveChangesAsync();
        }

        if (!context.Courses.Any())
        {
            var branches = await context.Branches.OrderBy(b => b.Id).ToListAsync();
            context.Courses.AddRange(
                new Course
                {
                    Name = "Higher Diploma in Software Development",
                    BranchId = branches[0].Id,
                    StartDate = new DateOnly(2026, 1, 12),
                    EndDate = new DateOnly(2026, 9, 30)
                },
                new Course
                {
                    Name = "BSc Data Analytics",
                    BranchId = branches[1].Id,
                    StartDate = new DateOnly(2026, 2, 2),
                    EndDate = new DateOnly(2026, 11, 25)
                },
                new Course
                {
                    Name = "Diploma in Cyber Security",
                    BranchId = branches[2].Id,
                    StartDate = new DateOnly(2026, 3, 3),
                    EndDate = new DateOnly(2026, 12, 5)
                });
            await context.SaveChangesAsync();
        }

        if (!context.CourseModules.Any())
        {
            var sampleCourse = await context.Courses.OrderBy(c => c.Id).FirstAsync();
            context.CourseModules.AddRange(
                new CourseModule
                {
                    CourseId = sampleCourse.Id,
                    Title = "ASP.NET Core MVC",
                    Description = "Server-side web development with MVC pattern.",
                    CreditHours = 10
                },
                new CourseModule
                {
                    CourseId = sampleCourse.Id,
                    Title = "Entity Framework Core",
                    Description = "Data modelling and persistence with SQLite.",
                    CreditHours = 10
                });
            await context.SaveChangesAsync();
        }

        if (!context.CourseTimetableSlots.Any())
        {
            var tcourse = await context.Courses.OrderBy(c => c.Id).FirstAsync();
            context.CourseTimetableSlots.AddRange(
                new CourseTimetableSlot
                {
                    CourseId = tcourse.Id,
                    DayOfWeek = 1,
                    StartTime = new TimeOnly(9, 0),
                    EndTime = new TimeOnly(11, 0),
                    Room = "Lab A",
                    Label = "MVC Workshop"
                },
                new CourseTimetableSlot
                {
                    CourseId = tcourse.Id,
                    DayOfWeek = 3,
                    StartTime = new TimeOnly(14, 0),
                    EndTime = new TimeOnly(16, 0),
                    Room = "Room 204",
                    Label = "EF Core Lab"
                });
            await context.SaveChangesAsync();
        }

        if (!context.StudentProfiles.Any())
        {
            context.StudentProfiles.AddRange(
                new StudentProfile
                {
                    IdentityUserId = student1User.Id,
                    Name = "Ayaan Khan",
                    Email = student1User.Email!,
                    Phone = "0851002001",
                    Address = "Dublin",
                    DOB = new DateOnly(2002, 5, 10),
                    StudentNumber = "STU1001"
                },
                new StudentProfile
                {
                    IdentityUserId = student2User.Id,
                    Name = "Sara Noor",
                    Email = student2User.Email!,
                    Phone = "0851002002",
                    Address = "Cork",
                    DOB = new DateOnly(2001, 8, 22),
                    StudentNumber = "STU1002"
                });
            await context.SaveChangesAsync();
        }

        if (!context.FacultyProfiles.Any())
        {
            context.FacultyProfiles.Add(new FacultyProfile
            {
                IdentityUserId = facultyUser.Id,
                Name = "Dr. Liam Murphy",
                Email = facultyUser.Email!,
                Phone = "0879001234"
            });
            await context.SaveChangesAsync();
        }

        var firstCourse = await context.Courses.OrderBy(c => c.Id).FirstAsync();
        var firstFaculty = await context.FacultyProfiles.OrderBy(f => f.Id).FirstAsync();
        var students = await context.StudentProfiles.OrderBy(s => s.Id).ToListAsync();

        if (!context.FacultyCourseAssignments.Any())
        {
            context.FacultyCourseAssignments.Add(new FacultyCourseAssignment
            {
                FacultyProfileId = firstFaculty.Id,
                CourseId = firstCourse.Id,
                IsTutor = true
            });
            await context.SaveChangesAsync();
        }

        if (!context.CourseEnrolments.Any())
        {
            foreach (var student in students)
            {
                context.CourseEnrolments.Add(new CourseEnrolment
                {
                    StudentProfileId = student.Id,
                    CourseId = firstCourse.Id,
                    EnrolDate = DateOnly.FromDateTime(DateTime.UtcNow.Date),
                    Status = "Active"
                });
            }
            await context.SaveChangesAsync();
        }

        var enrolments = await context.CourseEnrolments.ToListAsync();
        if (!context.AttendanceRecords.Any())
        {
            foreach (var enrolment in enrolments)
            {
                context.AttendanceRecords.AddRange(
                    new AttendanceRecord
                    {
                        CourseEnrolmentId = enrolment.Id,
                        WeekNumber = 1,
                        SessionDate = new DateOnly(2026, 1, 15),
                        Present = true
                    },
                    new AttendanceRecord
                    {
                        CourseEnrolmentId = enrolment.Id,
                        WeekNumber = 2,
                        SessionDate = new DateOnly(2026, 1, 22),
                        Present = enrolment.Id % 2 == 0
                    });
            }
            await context.SaveChangesAsync();
        }

        if (!context.Assignments.Any())
        {
            context.Assignments.AddRange(
                new Assignment { CourseId = firstCourse.Id, Title = "MVC Mini Project", MaxScore = 100, DueDate = new DateOnly(2026, 4, 1) },
                new Assignment { CourseId = firstCourse.Id, Title = "EF Core Portfolio", MaxScore = 100, DueDate = new DateOnly(2026, 5, 1) });
            await context.SaveChangesAsync();
        }

        var assignments = await context.Assignments.ToListAsync();
        if (!context.AssignmentResults.Any())
        {
            foreach (var student in students)
            {
                context.AssignmentResults.AddRange(
                    new AssignmentResult
                    {
                        AssignmentId = assignments[0].Id,
                        StudentProfileId = student.Id,
                        Score = student.Id % 2 == 0 ? 82 : 76,
                        Feedback = "Good fundamentals."
                    },
                    new AssignmentResult
                    {
                        AssignmentId = assignments[1].Id,
                        StudentProfileId = student.Id,
                        Score = student.Id % 2 == 0 ? 88 : 79,
                        Feedback = "Solid use of patterns."
                    });
            }
            await context.SaveChangesAsync();
        }

        if (!context.Exams.Any())
        {
            context.Exams.AddRange(
                new Exam
                {
                    CourseId = firstCourse.Id,
                    Title = "Mid-Term Exam",
                    Date = new DateOnly(2026, 6, 1),
                    MaxScore = 100,
                    ResultsReleased = false
                },
                new Exam
                {
                    CourseId = firstCourse.Id,
                    Title = "Final Exam",
                    Date = new DateOnly(2026, 8, 20),
                    MaxScore = 100,
                    ResultsReleased = true
                });
            await context.SaveChangesAsync();
        }

        var exams = await context.Exams.ToListAsync();
        if (!context.ExamResults.Any())
        {
            foreach (var student in students)
            {
                context.ExamResults.AddRange(
                    new ExamResult
                    {
                        ExamId = exams[0].Id,
                        StudentProfileId = student.Id,
                        Score = student.Id % 2 == 0 ? 69 : 72,
                        Grade = student.Id % 2 == 0 ? "B" : "B+"
                    },
                    new ExamResult
                    {
                        ExamId = exams[1].Id,
                        StudentProfileId = student.Id,
                        Score = student.Id % 2 == 0 ? 85 : 90,
                        Grade = student.Id % 2 == 0 ? "A" : "A+"
                    });
            }
            await context.SaveChangesAsync();
        }
    }

    private static async Task EnsureRolesAsync(RoleManager<IdentityRole> roleManager)
    {
        foreach (var role in new[] { RoleNames.Administrator, RoleNames.Faculty, RoleNames.Student })
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }
    }

    private static async Task<AppUser> EnsureUserAsync(
        UserManager<AppUser> userManager,
        string email,
        string password,
        string role)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new AppUser { UserName = email, Email = email, EmailConfirmed = true };
            var createResult = await userManager.CreateAsync(user, password);
            if (!createResult.Succeeded)
            {
                var reason = string.Join(", ", createResult.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Failed creating user {email}: {reason}");
            }
        }

        if (!await userManager.IsInRoleAsync(user, role))
        {
            await userManager.AddToRoleAsync(user, role);
        }

        return user;
    }
}
