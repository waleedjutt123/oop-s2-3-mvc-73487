using VgcCollege.Web.Models.Domain;

namespace VgcCollege.Web.Models.ViewModels;

public class StudentEnrolmentsViewModel
{
    public List<CourseEnrolment> Enrolments { get; set; } = [];
    public List<CourseTimetableSlot> TimetableSlots { get; set; } = [];
}

public class StudentExamStatusRow
{
    public string CourseName { get; set; } = string.Empty;
    public string ExamTitle { get; set; } = string.Empty;
    public DateOnly ExamDate { get; set; }
    public decimal MaxScore { get; set; }
    public bool ResultsReleased { get; set; }
    public decimal? Score { get; set; }
    public string? Grade { get; set; }
    public string StatusDisplay { get; set; } = string.Empty;
}

public class StudentProgressViewModel
{
    public decimal? AverageAssignmentPercent { get; set; }
    public int AssignmentCount { get; set; }
    public int CourseCount { get; set; }
}
