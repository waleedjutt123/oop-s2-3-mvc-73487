using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using VgcCollege.Web.Models.Domain;

namespace VgcCollege.Web.Models.ViewModels;

public class FacultyDashboardViewModel
{
    public List<Course> Courses { get; set; } = [];
    /// <summary></summary>
    public List<StudentProfile> Students { get; set; } = [];
    /// <summary></summary>
    public List<StudentProfile> ContactStudents { get; set; } = [];
    public List<CourseTimetableSlot> TimetableSlots { get; set; } = [];
}

public class AssignmentResultEditViewModel
{
    [Required]
    public int CourseId { get; set; }

    [Required]
    public int AssignmentId { get; set; }

    [Required]
    public int StudentProfileId { get; set; }

    [Range(0, 1000)]
    public decimal Score { get; set; }

    [StringLength(400)]
    public string Feedback { get; set; } = string.Empty;

    public List<SelectListItem> Assignments { get; set; } = [];
    public List<SelectListItem> Students { get; set; } = [];
}

public class ExamResultEditViewModel
{
    [Required]
    public int CourseId { get; set; }

    [Required]
    public int ExamId { get; set; }

    [Required]
    public int StudentProfileId { get; set; }

    [Range(0, 1000)]
    public decimal Score { get; set; }

    public List<SelectListItem> Exams { get; set; } = [];
    public List<SelectListItem> Students { get; set; } = [];
}
