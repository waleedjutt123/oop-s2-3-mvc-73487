using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using VgcCollege.Web.Models.Domain;

namespace VgcCollege.Web.Models.ViewModels;

public class AdminDashboardViewModel
{
    public List<Branch> Branches { get; set; } = [];
    public List<Course> Courses { get; set; } = [];
    public List<CourseEnrolment> Enrolments { get; set; } = [];
    public List<Exam> Exams { get; set; } = [];
    public List<StudentProfile> Students { get; set; } = [];
    public List<FacultyProfile> FacultyMembers { get; set; } = [];
    public List<FacultyCourseAssignment> StaffAssignments { get; set; } = [];
    public List<AttendanceRecord> RecentAttendance { get; set; } = [];
    public int StudentCount { get; set; }
    public int FacultyCount { get; set; }
    public int TotalEnrolmentCount { get; set; }
}

public class CreateCourseViewModel
{
    [Required, StringLength(120)]
    public string Name { get; set; } = string.Empty;

    [Required]
    public int BranchId { get; set; }

    [DataType(DataType.Date)]
    public DateOnly StartDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    [DataType(DataType.Date)]
    public DateOnly EndDate { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddMonths(6));

    public List<SelectListItem> Branches { get; set; } = [];
}

public class EnrolStudentViewModel
{
    [Required]
    public int StudentProfileId { get; set; }

    [Required]
    public int CourseId { get; set; }

    public List<SelectListItem> Students { get; set; } = [];
    public List<SelectListItem> Courses { get; set; } = [];
}

public class FacultyAssignmentViewModel
{
    [Required]
    public int FacultyProfileId { get; set; }

    [Required]
    public int CourseId { get; set; }

    public bool IsTutor { get; set; }

    public List<SelectListItem> Faculty { get; set; } = [];
    public List<SelectListItem> Courses { get; set; } = [];
}

public class AttendanceEntryViewModel
{
    [Required]
    public int CourseEnrolmentId { get; set; }

    [Range(1, 52)]
    public int WeekNumber { get; set; }

    [DataType(DataType.Date)]
    public DateOnly SessionDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    public bool Present { get; set; }

    public List<SelectListItem> Enrolments { get; set; } = [];
}

public class CreateStudentViewModel
{
    [Required, StringLength(120)]
    public string Name { get; set; } = string.Empty;

    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required, Phone, StringLength(30)]
    public string Phone { get; set; } = string.Empty;

    [Required, StringLength(200)]
    public string Address { get; set; } = string.Empty;

    [DataType(DataType.Date)]
    public DateOnly DOB { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddYears(-20));

    [Required, StringLength(30)]
    public string StudentNumber { get; set; } = string.Empty;

    [Required, DataType(DataType.Password), MinLength(8)]
    public string Password { get; set; } = string.Empty;

    [Required, DataType(DataType.Password), Compare(nameof(Password))]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public class CreateFacultyViewModel
{
    [Required, StringLength(120)]
    public string Name { get; set; } = string.Empty;

    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required, Phone, StringLength(30)]
    public string Phone { get; set; } = string.Empty;

    [Required, DataType(DataType.Password), MinLength(8)]
    public string Password { get; set; } = string.Empty;

    [Required, DataType(DataType.Password), Compare(nameof(Password))]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public class EditCourseViewModel
{
    public int Id { get; set; }

    [Required, StringLength(120)]
    public string Name { get; set; } = string.Empty;

    [Required]
    public int BranchId { get; set; }

    [DataType(DataType.Date)]
    public DateOnly StartDate { get; set; }

    [DataType(DataType.Date)]
    public DateOnly EndDate { get; set; }

    public List<SelectListItem> Branches { get; set; } = [];
}

public class CourseModuleViewModel
{
    public int Id { get; set; }
    public int CourseId { get; set; }

    [Required, StringLength(120)]
    public string Title { get; set; } = string.Empty;

    [StringLength(500)]
    public string Description { get; set; } = string.Empty;

    [Range(1, 120)]
    public int CreditHours { get; set; } = 5;

    public string CourseName { get; set; } = string.Empty;
}

public class CreateAssignmentAdminViewModel
{
    public int CourseId { get; set; }
    public string CourseName { get; set; } = string.Empty;

    [Required, StringLength(120)]
    public string Title { get; set; } = string.Empty;

    [Range(1, 1000)]
    public decimal MaxScore { get; set; } = 100;

    [DataType(DataType.Date)]
    public DateOnly DueDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);
}

public class CreateExamAdminViewModel
{
    public int CourseId { get; set; }
    public string CourseName { get; set; } = string.Empty;

    [Required, StringLength(120)]
    public string Title { get; set; } = string.Empty;

    [DataType(DataType.Date)]
    public DateOnly Date { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    [Range(1, 1000)]
    public decimal MaxScore { get; set; } = 100;

    /// <summary></summary>
    public bool ResultsReleased { get; set; }
}

public class CourseTimetableSlotViewModel
{
    public int Id { get; set; }
    public int CourseId { get; set; }
    public string CourseName { get; set; } = string.Empty;

    /// <summary></summary>
    [Range(0, 6)]
    public int DayOfWeek { get; set; } = 1;

    public TimeOnly StartTime { get; set; } = new TimeOnly(9, 0);
    public TimeOnly EndTime { get; set; } = new TimeOnly(10, 0);

    [StringLength(80)]
    public string Room { get; set; } = string.Empty;

    [StringLength(120)]
    public string Label { get; set; } = string.Empty;
}
