using System.Diagnostics;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VgcCollege.Web.Data;
using VgcCollege.Web.Models;
using VgcCollege.Web.Models.Security;
using VgcCollege.Web.Models.ViewModels;

namespace VgcCollege.Web.Controllers;

public class HomeController(ApplicationDbContext context) : Controller
{
    [Authorize]
    public async Task<IActionResult> Index()
    {
        var vm = new HomeIndexViewModel();

        if (User.IsInRole(RoleNames.Administrator))
        {
            vm.AdminSummary = new AdminHomeSummaryViewModel
            {
                BranchCount = await context.Branches.CountAsync(),
                CourseCount = await context.Courses.CountAsync(),
                StudentCount = await context.StudentProfiles.CountAsync(),
                FacultyCount = await context.FacultyProfiles.CountAsync(),
                EnrolmentCount = await context.CourseEnrolments.CountAsync()
            };
        }
        else if (User.IsInRole(RoleNames.Faculty))
        {
            var uid = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            vm.FacultyAssignedCourseCount = await context.FacultyProfiles
                .Where(f => f.IdentityUserId == uid)
                .Join(context.FacultyCourseAssignments, f => f.Id, a => a.FacultyProfileId, (_, a) => a.CourseId)
                .Distinct()
                .CountAsync();
        }
        else if (User.IsInRole(RoleNames.Student))
        {
            var uid = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var profile = await context.StudentProfiles.AsNoTracking().FirstOrDefaultAsync(s => s.IdentityUserId == uid);
            if (profile is not null)
            {
                var courseCount = await context.CourseEnrolments.CountAsync(e => e.StudentProfileId == profile.Id);
                var results = await context.AssignmentResults
                    .AsNoTracking()
                    .Include(r => r.Assignment)
                    .Where(r => r.StudentProfileId == profile.Id)
                    .ToListAsync();

                decimal? avg = null;
                if (results.Count > 0)
                {
                    double sum = 0;
                    foreach (var r in results)
                    {
                        var max = r.Assignment?.MaxScore ?? 0;
                        if (max > 0)
                        {
                            sum += (double)(r.Score / max * 100m);
                        }
                    }

                    avg = (decimal)(sum / results.Count);
                }

                vm.StudentProgress = new StudentProgressViewModel
                {
                    CourseCount = courseCount,
                    AssignmentCount = results.Count,
                    AverageAssignmentPercent = avg
                };
            }
        }

        return View(vm);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
