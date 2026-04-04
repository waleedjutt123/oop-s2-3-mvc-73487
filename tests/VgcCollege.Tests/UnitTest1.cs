using Microsoft.EntityFrameworkCore;
using VgcCollege.Web.Data;
using VgcCollege.Web.Models.Domain;
using VgcCollege.Web.Services;

namespace VgcCollege.Tests;

public class CollegeServicesTests
{
    [Fact]
    public async Task EnrolStudentAsync_ShouldSucceed_ForValidData()
    {
        await using var context = BuildContext();
        var (studentId, courseId, _) = await SeedCoreDataAsync(context);
        var service = new EnrolmentService(context);

        var result = await service.EnrolStudentAsync(studentId, courseId);

        Assert.True(result.IsSuccess);
        Assert.Single(context.CourseEnrolments.Where(e => e.StudentProfileId == studentId && e.CourseId == courseId));
    }

    [Fact]
    public async Task EnrolStudentAsync_ShouldFail_WhenStudentMissing()
    {
        await using var context = BuildContext();
        var (_, courseId, _) = await SeedCoreDataAsync(context);
        var service = new EnrolmentService(context);

        var result = await service.EnrolStudentAsync(999, courseId);

        Assert.False(result.IsSuccess);
        Assert.Contains("not found", result.Message);
    }

    [Fact]
    public async Task EnrolStudentAsync_ShouldFail_ForDuplicateEnrolment()
    {
        await using var context = BuildContext();
        var (studentId, courseId, _) = await SeedCoreDataAsync(context);
        context.CourseEnrolments.Add(new CourseEnrolment
        {
            StudentProfileId = studentId,
            CourseId = courseId,
            EnrolDate = DateOnly.FromDateTime(DateTime.Today),
            Status = "Active"
        });
        await context.SaveChangesAsync();

        var service = new EnrolmentService(context);
        var result = await service.EnrolStudentAsync(studentId, courseId);

        Assert.False(result.IsSuccess);
        Assert.Contains("already enrolled", result.Message);
    }

    [Fact]
    public async Task EnrolStudentAsync_ShouldFail_ForCompletedCourse()
    {
        await using var context = BuildContext();
        var (studentId, _, _) = await SeedCoreDataAsync(context);
        var pastCourse = new Course
        {
            Name = "Old Course",
            BranchId = 1,
            StartDate = new DateOnly(2020, 1, 1),
            EndDate = new DateOnly(2020, 12, 1)
        };
        context.Courses.Add(pastCourse);
        await context.SaveChangesAsync();

        var service = new EnrolmentService(context);
        var result = await service.EnrolStudentAsync(studentId, pastCourse.Id);

        Assert.False(result.IsSuccess);
        Assert.Contains("completed", result.Message);
    }

    [Fact]
    public async Task GetExamStatusRowsForStudentAsync_ShouldHideScoresUntilReleased()
    {
        await using var context = BuildContext();
        var (studentId, courseId, userId) = await SeedCoreDataAsync(context);
        var releasedExam = new Exam { CourseId = courseId, Title = "Released", Date = DateOnly.FromDateTime(DateTime.Today), MaxScore = 100, ResultsReleased = true };
        var hiddenExam = new Exam { CourseId = courseId, Title = "Hidden", Date = DateOnly.FromDateTime(DateTime.Today), MaxScore = 100, ResultsReleased = false };
        context.Exams.AddRange(releasedExam, hiddenExam);
        await context.SaveChangesAsync();

        context.ExamResults.AddRange(
            new ExamResult { ExamId = releasedExam.Id, StudentProfileId = studentId, Score = 80, Grade = "B" },
            new ExamResult { ExamId = hiddenExam.Id, StudentProfileId = studentId, Score = 95, Grade = "A" });
        await context.SaveChangesAsync();

        context.CourseEnrolments.Add(new CourseEnrolment
        {
            StudentProfileId = studentId,
            CourseId = courseId,
            EnrolDate = DateOnly.FromDateTime(DateTime.Today),
            Status = "Active"
        });
        await context.SaveChangesAsync();

        var service = new ResultVisibilityService(context);
        var rows = await service.GetExamStatusRowsForStudentAsync(userId);

        Assert.Equal(2, rows.Count);
        var hiddenRow = rows.Single(r => r.ExamTitle == "Hidden");
        Assert.False(hiddenRow.ResultsReleased);
        Assert.Null(hiddenRow.Score);
        Assert.Contains("pending", hiddenRow.StatusDisplay, StringComparison.OrdinalIgnoreCase);

        var releasedRow = rows.Single(r => r.ExamTitle == "Released");
        Assert.True(releasedRow.ResultsReleased);
        Assert.Equal(80, releasedRow.Score);
    }

    [Fact]
    public async Task ResultVisibilityService_ShouldOnlyReturnReleasedResults()
    {
        await using var context = BuildContext();
        var (studentId, courseId, userId) = await SeedCoreDataAsync(context);
        var releasedExam = new Exam { CourseId = courseId, Title = "Released", Date = DateOnly.FromDateTime(DateTime.Today), MaxScore = 100, ResultsReleased = true };
        var hiddenExam = new Exam { CourseId = courseId, Title = "Hidden", Date = DateOnly.FromDateTime(DateTime.Today), MaxScore = 100, ResultsReleased = false };
        context.Exams.AddRange(releasedExam, hiddenExam);
        await context.SaveChangesAsync();

        context.ExamResults.AddRange(
            new ExamResult { ExamId = releasedExam.Id, StudentProfileId = studentId, Score = 80, Grade = "B" },
            new ExamResult { ExamId = hiddenExam.Id, StudentProfileId = studentId, Score = 95, Grade = "A" });
        await context.SaveChangesAsync();

        var service = new ResultVisibilityService(context);
        var visible = await service.GetVisibleExamResultsForStudentAsync(userId);

        Assert.Single(visible);
        Assert.Equal("Released", visible.Single().Exam!.Title);
    }

    [Fact]
    public async Task FacultyAccessService_ShouldReturnOnlyAssignedStudents()
    {
        await using var context = BuildContext();
        var (studentId, courseId, _) = await SeedCoreDataAsync(context);
        context.CourseEnrolments.Add(new CourseEnrolment
        {
            StudentProfileId = studentId,
            CourseId = courseId,
            EnrolDate = DateOnly.FromDateTime(DateTime.Today),
            Status = "Active"
        });
        var otherStudent = new StudentProfile
        {
            IdentityUserId = "student-other",
            Name = "Other",
            Email = "other@x.com",
            Phone = "1",
            Address = "X",
            DOB = new DateOnly(2000, 1, 1),
            StudentNumber = "S-2"
        };
        context.StudentProfiles.Add(otherStudent);
        await context.SaveChangesAsync();
        context.CourseEnrolments.Add(new CourseEnrolment
        {
            StudentProfileId = otherStudent.Id,
            CourseId = courseId,
            EnrolDate = DateOnly.FromDateTime(DateTime.Today),
            Status = "Active"
        });
        await context.SaveChangesAsync();

        var faculty = new FacultyProfile { IdentityUserId = "faculty-1", Name = "Faculty", Email = "f@x.com", Phone = "123" };
        context.FacultyProfiles.Add(faculty);
        await context.SaveChangesAsync();
        context.FacultyCourseAssignments.Add(new FacultyCourseAssignment { FacultyProfileId = faculty.Id, CourseId = courseId, IsTutor = true });
        await context.SaveChangesAsync();

        var service = new FacultyAccessService(context);
        var students = await service.GetStudentsForFacultyAsync("faculty-1");

        Assert.Contains(studentId, students.Select(s => s.Id));
        Assert.Contains(otherStudent.Id, students.Select(s => s.Id));
    }

    [Fact]
    public async Task GetStudentsForTutorContactAsync_ShouldBeEmpty_WhenFacultyNotTutor()
    {
        await using var context = BuildContext();
        var (studentId, courseId, _) = await SeedCoreDataAsync(context);
        context.CourseEnrolments.Add(new CourseEnrolment
        {
            StudentProfileId = studentId,
            CourseId = courseId,
            EnrolDate = DateOnly.FromDateTime(DateTime.Today),
            Status = "Active"
        });
        var faculty = new FacultyProfile { IdentityUserId = "faculty-nt", Name = "FacultyNT", Email = "nt@x.com", Phone = "123" };
        context.FacultyProfiles.Add(faculty);
        await context.SaveChangesAsync();
        context.FacultyCourseAssignments.Add(new FacultyCourseAssignment
        {
            FacultyProfileId = faculty.Id,
            CourseId = courseId,
            IsTutor = false
        });
        await context.SaveChangesAsync();

        var service = new FacultyAccessService(context);
        var contact = await service.GetStudentsForTutorContactAsync("faculty-nt");

        Assert.Empty(contact);
    }

    [Fact]
    public async Task GetStudentsForTutorContactAsync_ShouldReturnStudents_WhenTutor()
    {
        await using var context = BuildContext();
        var (studentId, courseId, _) = await SeedCoreDataAsync(context);
        context.CourseEnrolments.Add(new CourseEnrolment
        {
            StudentProfileId = studentId,
            CourseId = courseId,
            EnrolDate = DateOnly.FromDateTime(DateTime.Today),
            Status = "Active"
        });
        var faculty = new FacultyProfile { IdentityUserId = "faculty-t", Name = "FacultyT", Email = "t@x.com", Phone = "123" };
        context.FacultyProfiles.Add(faculty);
        await context.SaveChangesAsync();
        context.FacultyCourseAssignments.Add(new FacultyCourseAssignment
        {
            FacultyProfileId = faculty.Id,
            CourseId = courseId,
            IsTutor = true
        });
        await context.SaveChangesAsync();

        var service = new FacultyAccessService(context);
        var contact = await service.GetStudentsForTutorContactAsync("faculty-t");

        Assert.Single(contact);
        Assert.Equal(studentId, contact[0].Id);
    }

    [Fact]
    public async Task FacultyCanAccessCourseAsync_ShouldRespectAssignments()
    {
        await using var context = BuildContext();
        var (_, courseId, _) = await SeedCoreDataAsync(context);
        var faculty = new FacultyProfile { IdentityUserId = "faculty-2", Name = "Faculty2", Email = "f2@x.com", Phone = "123" };
        context.FacultyProfiles.Add(faculty);
        await context.SaveChangesAsync();
        context.FacultyCourseAssignments.Add(new FacultyCourseAssignment { FacultyProfileId = faculty.Id, CourseId = courseId, IsTutor = false });
        await context.SaveChangesAsync();

        var service = new FacultyAccessService(context);
        Assert.True(await service.FacultyCanAccessCourseAsync("faculty-2", courseId));
        Assert.False(await service.FacultyCanAccessCourseAsync("faculty-2", 999));
    }

    [Fact]
    public void GradeService_ShouldCalculateLetterGrade()
    {
        Assert.Equal("A", GradeService.CalculateGrade(85, 100));
        Assert.Equal("B", GradeService.CalculateGrade(72, 100));
        Assert.Equal("C", GradeService.CalculateGrade(57, 100));
        Assert.Equal("D", GradeService.CalculateGrade(42, 100));
        Assert.Equal("F", GradeService.CalculateGrade(20, 100));
    }

    [Fact]
    public void GradeService_ShouldThrow_ForInvalidScore()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => GradeService.CalculateGrade(101, 100));
    }

    private static ApplicationDbContext BuildContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new ApplicationDbContext(options);
    }

    private static async Task<(int StudentId, int CourseId, string IdentityUserId)> SeedCoreDataAsync(ApplicationDbContext context)
    {
        var branch = new Branch { Name = "Branch", Address = "Address" };
        context.Branches.Add(branch);
        await context.SaveChangesAsync();

        var course = new Course
        {
            Name = "Course",
            BranchId = branch.Id,
            StartDate = DateOnly.FromDateTime(DateTime.Today),
            EndDate = DateOnly.FromDateTime(DateTime.Today.AddMonths(4))
        };
        context.Courses.Add(course);

        var student = new StudentProfile
        {
            IdentityUserId = "student-user-1",
            Name = "Student",
            Email = "student@x.com",
            Phone = "123",
            Address = "Address",
            DOB = new DateOnly(2001, 1, 1),
            StudentNumber = "S-1"
        };
        context.StudentProfiles.Add(student);

        await context.SaveChangesAsync();
        return (student.Id, course.Id, student.IdentityUserId);
    }
}
