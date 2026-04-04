using Microsoft.EntityFrameworkCore;
using VgcCollege.Web.Data;
using VgcCollege.Web.Models.Domain;
using VgcCollege.Web.Models.ViewModels;

namespace VgcCollege.Web.Services;

public class ResultVisibilityService(ApplicationDbContext context)
{
    public async Task<List<ExamResult>> GetVisibleExamResultsForStudentAsync(string identityUserId)
    {
        var studentProfile = await context.StudentProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.IdentityUserId == identityUserId);
        if (studentProfile is null)
        {
            return [];
        }

        return await context.ExamResults
            .AsNoTracking()
            .Include(r => r.Exam)
            .Where(r => r.StudentProfileId == studentProfile.Id && r.Exam != null && r.Exam.ResultsReleased)
            .ToListAsync();
    }

    /// <summary>
    ///  <see cref="Exam.ResultsReleased"/> .
    /// </summary>
    public async Task<List<StudentExamStatusRow>> GetExamStatusRowsForStudentAsync(string identityUserId)
    {
        var studentProfile = await context.StudentProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.IdentityUserId == identityUserId);
        if (studentProfile is null)
        {
            return [];
        }

        var courseIds = await context.CourseEnrolments
            .AsNoTracking()
            .Where(e => e.StudentProfileId == studentProfile.Id)
            .Select(e => e.CourseId)
            .Distinct()
            .ToListAsync();

        var exams = await context.Exams
            .AsNoTracking()
            .Include(e => e.Course)
            .Where(e => courseIds.Contains(e.CourseId))
            .OrderBy(e => e.Date)
            .ToListAsync();

        var resultsByExamId = await context.ExamResults
            .AsNoTracking()
            .Where(r => r.StudentProfileId == studentProfile.Id)
            .ToDictionaryAsync(r => r.ExamId, r => r);

        var rows = new List<StudentExamStatusRow>();
        foreach (var exam in exams)
        {
            resultsByExamId.TryGetValue(exam.Id, out var result);
            var row = new StudentExamStatusRow
            {
                CourseName = exam.Course?.Name ?? "",
                ExamTitle = exam.Title,
                ExamDate = exam.Date,
                MaxScore = exam.MaxScore,
                ResultsReleased = exam.ResultsReleased
            };

            if (!exam.ResultsReleased)
            {
                row.StatusDisplay = "Provisional / Pending — results not released yet";
                row.Score = null;
                row.Grade = null;
            }
            else if (result is null)
            {
                row.StatusDisplay = "Released — awaiting mark";
                row.Score = null;
                row.Grade = null;
            }
            else
            {
                row.StatusDisplay = "Released";
                row.Score = result.Score;
                row.Grade = result.Grade;
            }

            rows.Add(row);
        }

        return rows;
    }
}
