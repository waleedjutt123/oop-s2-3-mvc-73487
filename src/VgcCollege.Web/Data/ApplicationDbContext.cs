using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VgcCollege.Web.Models.Domain;

namespace VgcCollege.Web.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<AppUser>(options)
{
    public DbSet<Branch> Branches => Set<Branch>();
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<StudentProfile> StudentProfiles => Set<StudentProfile>();
    public DbSet<FacultyProfile> FacultyProfiles => Set<FacultyProfile>();
    public DbSet<FacultyCourseAssignment> FacultyCourseAssignments => Set<FacultyCourseAssignment>();
    public DbSet<CourseEnrolment> CourseEnrolments => Set<CourseEnrolment>();
    public DbSet<AttendanceRecord> AttendanceRecords => Set<AttendanceRecord>();
    public DbSet<Assignment> Assignments => Set<Assignment>();
    public DbSet<AssignmentResult> AssignmentResults => Set<AssignmentResult>();
    public DbSet<Exam> Exams => Set<Exam>();
    public DbSet<ExamResult> ExamResults => Set<ExamResult>();
    public DbSet<CourseModule> CourseModules => Set<CourseModule>();
    public DbSet<CourseTimetableSlot> CourseTimetableSlots => Set<CourseTimetableSlot>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<StudentProfile>()
            .HasIndex(s => s.StudentNumber)
            .IsUnique();

        builder.Entity<StudentProfile>()
            .HasOne(s => s.IdentityUser)
            .WithMany()
            .HasForeignKey(s => s.IdentityUserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<FacultyProfile>()
            .HasOne(s => s.IdentityUser)
            .WithMany()
            .HasForeignKey(s => s.IdentityUserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<FacultyCourseAssignment>()
            .HasIndex(x => new { x.FacultyProfileId, x.CourseId })
            .IsUnique();

        builder.Entity<CourseEnrolment>()
            .HasIndex(x => new { x.StudentProfileId, x.CourseId })
            .IsUnique();

        builder.Entity<AttendanceRecord>()
            .HasIndex(x => new { x.CourseEnrolmentId, x.WeekNumber })
            .IsUnique();

        builder.Entity<AssignmentResult>()
            .HasIndex(x => new { x.AssignmentId, x.StudentProfileId })
            .IsUnique();

        builder.Entity<ExamResult>()
            .HasIndex(x => new { x.ExamId, x.StudentProfileId })
            .IsUnique();

        builder.Entity<CourseModule>()
            .HasIndex(x => new { x.CourseId, x.Title });

        builder.Entity<CourseTimetableSlot>()
            .HasIndex(x => new { x.CourseId, x.DayOfWeek, x.StartTime });
    }
}
