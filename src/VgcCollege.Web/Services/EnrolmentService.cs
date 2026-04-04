using Microsoft.EntityFrameworkCore;
using VgcCollege.Web.Data;
using VgcCollege.Web.Models.Domain;

namespace VgcCollege.Web.Services;

public class EnrolmentService(ApplicationDbContext context)
{
    public async Task<(bool IsSuccess, string Message)> EnrolStudentAsync(int studentProfileId, int courseId)
    {
        var studentExists = await context.StudentProfiles.AnyAsync(s => s.Id == studentProfileId);
        if (!studentExists)
        {
            return (false, "Student profile not found.");
        }

        var course = await context.Courses.FindAsync(courseId);
        if (course is null)
        {
            return (false, "Course not found.");
        }

        if (course.EndDate < DateOnly.FromDateTime(DateTime.UtcNow))
        {
            return (false, "Cannot enrol in a completed course.");
        }

        var exists = await context.CourseEnrolments
            .AnyAsync(e => e.StudentProfileId == studentProfileId && e.CourseId == courseId);
        if (exists)
        {
            return (false, "Student is already enrolled in this course.");
        }

        context.CourseEnrolments.Add(new CourseEnrolment
        {
            StudentProfileId = studentProfileId,
            CourseId = courseId,
            EnrolDate = DateOnly.FromDateTime(DateTime.UtcNow),
            Status = "Active"
        });

        await context.SaveChangesAsync();
        return (true, "Student enrolled successfully.");
    }
}
