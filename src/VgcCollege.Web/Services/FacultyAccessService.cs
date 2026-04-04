using Microsoft.EntityFrameworkCore;
using VgcCollege.Web.Data;
using VgcCollege.Web.Models.Domain;

namespace VgcCollege.Web.Services;

public class FacultyAccessService(ApplicationDbContext context)
{
    public async Task<List<StudentProfile>> GetStudentsForFacultyAsync(string facultyIdentityUserId)
    {
        var facultyProfile = await context.FacultyProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(f => f.IdentityUserId == facultyIdentityUserId);
        if (facultyProfile is null)
        {
            return [];
        }

        var courseIds = await context.FacultyCourseAssignments
            .AsNoTracking()
            .Where(a => a.FacultyProfileId == facultyProfile.Id)
            .Select(a => a.CourseId)
            .ToListAsync();

        return await context.CourseEnrolments
            .AsNoTracking()
            .Where(e => courseIds.Contains(e.CourseId))
            .Select(e => e.StudentProfile!)
            .Distinct()
            .OrderBy(s => s.Name)
            .ToListAsync();
    }

    /// <summary>
    ///  <see cref="FacultyCourseAssignment.IsTutor"/> 
    /// </summary>
    public async Task<List<StudentProfile>> GetStudentsForTutorContactAsync(string facultyIdentityUserId)
    {
        var facultyProfile = await context.FacultyProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(f => f.IdentityUserId == facultyIdentityUserId);
        if (facultyProfile is null)
        {
            return [];
        }

        var courseIds = await context.FacultyCourseAssignments
            .AsNoTracking()
            .Where(a => a.FacultyProfileId == facultyProfile.Id && a.IsTutor)
            .Select(a => a.CourseId)
            .ToListAsync();

        if (courseIds.Count == 0)
        {
            return [];
        }

        return await context.CourseEnrolments
            .AsNoTracking()
            .Where(e => courseIds.Contains(e.CourseId))
            .Select(e => e.StudentProfile!)
            .Distinct()
            .OrderBy(s => s.Name)
            .ToListAsync();
    }

    public async Task<bool> FacultyCanAccessCourseAsync(string facultyIdentityUserId, int courseId)
    {
        var facultyProfile = await context.FacultyProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(f => f.IdentityUserId == facultyIdentityUserId);
        if (facultyProfile is null)
        {
            return false;
        }

        return await context.FacultyCourseAssignments
            .AsNoTracking()
            .AnyAsync(a => a.FacultyProfileId == facultyProfile.Id && a.CourseId == courseId);
    }
}
