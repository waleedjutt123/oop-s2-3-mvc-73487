using System.ComponentModel.DataAnnotations;

namespace VgcCollege.Web.Models.Domain;

public class Branch
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(200)]
    public string Address { get; set; } = string.Empty;

    public ICollection<Course> Courses { get; set; } = new List<Course>();
}

public class Course
{
    public int Id { get; set; }

    [Required, StringLength(120)]
    public string Name { get; set; } = string.Empty;

    [Required]
    public int BranchId { get; set; }

    public Branch? Branch { get; set; }

    [DataType(DataType.Date)]
    public DateOnly StartDate { get; set; }

    [DataType(DataType.Date)]
    public DateOnly EndDate { get; set; }

    public ICollection<CourseEnrolment> Enrolments { get; set; } = new List<CourseEnrolment>();
    public ICollection<FacultyCourseAssignment> FacultyAssignments { get; set; } = new List<FacultyCourseAssignment>();
    public ICollection<Assignment> Assignments { get; set; } = new List<Assignment>();
    public ICollection<Exam> Exams { get; set; } = new List<Exam>();
    public ICollection<CourseModule> Modules { get; set; } = new List<CourseModule>();
    public ICollection<CourseTimetableSlot> TimetableSlots { get; set; } = new List<CourseTimetableSlot>();
}

/// <summary>.</summary>
public class CourseTimetableSlot
{
    public int Id { get; set; }
    public int CourseId { get; set; }
    public Course? Course { get; set; }

    /// <summary> <see cref="System.DayOfWeek"/>).</summary>
    [Range(0, 6)]
    public int DayOfWeek { get; set; }

    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }

    [StringLength(80)]
    public string Room { get; set; } = string.Empty;

    [StringLength(120)]
    public string Label { get; set; } = string.Empty;
}

public class CourseModule
{
    public int Id { get; set; }
    public int CourseId { get; set; }
    public Course? Course { get; set; }

    [Required, StringLength(120)]
    public string Title { get; set; } = string.Empty;

    [StringLength(500)]
    public string Description { get; set; } = string.Empty;

    [Range(1, 120)]
    public int CreditHours { get; set; } = 5;
}

public class StudentProfile
{
    public int Id { get; set; }

    [Required]
    public string IdentityUserId { get; set; } = string.Empty;

    public AppUser? IdentityUser { get; set; }

    [Required, StringLength(120)]
    public string Name { get; set; } = string.Empty;

    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required, Phone, StringLength(30)]
    public string Phone { get; set; } = string.Empty;

    [Required, StringLength(200)]
    public string Address { get; set; } = string.Empty;

    [DataType(DataType.Date)]
    public DateOnly DOB { get; set; }

    [Required, StringLength(30)]
    public string StudentNumber { get; set; } = string.Empty;

    public ICollection<CourseEnrolment> Enrolments { get; set; } = new List<CourseEnrolment>();
    public ICollection<AssignmentResult> AssignmentResults { get; set; } = new List<AssignmentResult>();
    public ICollection<ExamResult> ExamResults { get; set; } = new List<ExamResult>();
}

public class FacultyProfile
{
    public int Id { get; set; }

    [Required]
    public string IdentityUserId { get; set; } = string.Empty;

    public AppUser? IdentityUser { get; set; }

    [Required, StringLength(120)]
    public string Name { get; set; } = string.Empty;

    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required, Phone, StringLength(30)]
    public string Phone { get; set; } = string.Empty;

    public ICollection<FacultyCourseAssignment> CourseAssignments { get; set; } = new List<FacultyCourseAssignment>();
}

public class FacultyCourseAssignment
{
    public int Id { get; set; }
    public int FacultyProfileId { get; set; }
    public FacultyProfile? FacultyProfile { get; set; }

    public int CourseId { get; set; }
    public Course? Course { get; set; }

    public bool IsTutor { get; set; }
}

public class CourseEnrolment
{
    public int Id { get; set; }
    public int StudentProfileId { get; set; }
    public StudentProfile? StudentProfile { get; set; }

    public int CourseId { get; set; }
    public Course? Course { get; set; }

    [DataType(DataType.Date)]
    public DateOnly EnrolDate { get; set; }

    [Required, StringLength(30)]
    public string Status { get; set; } = "Active";

    public ICollection<AttendanceRecord> AttendanceRecords { get; set; } = new List<AttendanceRecord>();
}

public class AttendanceRecord
{
    public int Id { get; set; }
    public int CourseEnrolmentId { get; set; }
    public CourseEnrolment? CourseEnrolment { get; set; }

    [Range(1, 52)]
    public int WeekNumber { get; set; }

    [DataType(DataType.Date)]
    public DateOnly SessionDate { get; set; }

    public bool Present { get; set; }
}

public class Assignment
{
    public int Id { get; set; }
    public int CourseId { get; set; }
    public Course? Course { get; set; }

    [Required, StringLength(120)]
    public string Title { get; set; } = string.Empty;

    [Range(1, 1000)]
    public decimal MaxScore { get; set; }

    [DataType(DataType.Date)]
    public DateOnly DueDate { get; set; }

    public ICollection<AssignmentResult> Results { get; set; } = new List<AssignmentResult>();
}

public class AssignmentResult
{
    public int Id { get; set; }
    public int AssignmentId { get; set; }
    public Assignment? Assignment { get; set; }

    public int StudentProfileId { get; set; }
    public StudentProfile? StudentProfile { get; set; }

    [Range(0, 1000)]
    public decimal Score { get; set; }

    [StringLength(400)]
    public string Feedback { get; set; } = string.Empty;
}

public class Exam
{
    public int Id { get; set; }
    public int CourseId { get; set; }
    public Course? Course { get; set; }

    [Required, StringLength(120)]
    public string Title { get; set; } = string.Empty;

    [DataType(DataType.Date)]
    public DateOnly Date { get; set; }

    [Range(1, 1000)]
    public decimal MaxScore { get; set; }

    public bool ResultsReleased { get; set; }

    public ICollection<ExamResult> Results { get; set; } = new List<ExamResult>();
}

public class ExamResult
{
    public int Id { get; set; }
    public int ExamId { get; set; }
    public Exam? Exam { get; set; }

    public int StudentProfileId { get; set; }
    public StudentProfile? StudentProfile { get; set; }

    [Range(0, 1000)]
    public decimal Score { get; set; }

    [StringLength(5)]
    public string Grade { get; set; } = "N/A";
}
