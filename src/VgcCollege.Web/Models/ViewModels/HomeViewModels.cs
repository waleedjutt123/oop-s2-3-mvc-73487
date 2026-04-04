namespace VgcCollege.Web.Models.ViewModels;

public class HomeIndexViewModel
{
    public AdminHomeSummaryViewModel? AdminSummary { get; set; }
    public int FacultyAssignedCourseCount { get; set; }
    public StudentProgressViewModel? StudentProgress { get; set; }
}

public class AdminHomeSummaryViewModel
{
    public int BranchCount { get; set; }
    public int CourseCount { get; set; }
    public int StudentCount { get; set; }
    public int FacultyCount { get; set; }
    public int EnrolmentCount { get; set; }
}
