using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TeacherCorrector.Api.Reading;
using TeacherCorrector.Api.Services;

namespace TeacherCorrector.Api.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : IdentityDbContext<ApplicationUser>(options), IDataProtectionKeyContext
{
    public DbSet<School> Schools => Set<School>();
    public DbSet<Classroom> Classrooms => Set<Classroom>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<Assignment> Assignments => Set<Assignment>();
    public DbSet<Submission> Submissions => Set<Submission>();
    public DbSet<SubmissionPage> SubmissionPages => Set<SubmissionPage>();
    public DbSet<PageReading> PageReadings => Set<PageReading>();
    public DbSet<CopyGrading> CopyGradings => Set<CopyGrading>();
    public DbSet<AiCharge> AiCharges => Set<AiCharge>();
    public DbSet<CreditGrant> CreditGrants => Set<CreditGrant>();
    public DbSet<DemoTrial> DemoTrials => Set<DemoTrial>();

    /// <summary>The keys that protect the session cookies.</summary>
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.Entity<ApplicationUser>(user =>
        {
            user.Property(u => u.FirstName).HasMaxLength(100);
            user.Property(u => u.LastName).HasMaxLength(100);
            user.HasOne(u => u.School).WithMany(s => s.Teachers).HasForeignKey(u => u.SchoolId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<School>(school =>
        {
            school.Property(s => s.Name).HasMaxLength(100);
            school.Property(s => s.JoinCode).HasMaxLength(SchoolCode.Length);
            school.HasIndex(s => s.JoinCode).IsUnique();
            // One to one, hence a unique index: a person heads a single school.
            school.HasOne(s => s.Head).WithOne().HasForeignKey<School>(s => s.HeadId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<Classroom>(classroom =>
        {
            classroom.Property(c => c.Name).HasMaxLength(100);
            // Stored by number: names would sort CP after CM2.
            classroom.HasOne(c => c.Teacher).WithMany().HasForeignKey(c => c.TeacherId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<Student>(student =>
        {
            student.Property(s => s.FirstName).HasMaxLength(100);
            student.Property(s => s.LastName).HasMaxLength(100);
            student.HasOne(s => s.Classroom).WithMany(c => c.Students).HasForeignKey(s => s.ClassroomId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<Assignment>(assignment =>
        {
            assignment.Property(a => a.Title).HasMaxLength(200);
            assignment.Property(a => a.Kind).HasConversion<string>().HasMaxLength(20);
            assignment.HasOne(a => a.Classroom).WithMany(c => c.Assignments).HasForeignKey(a => a.ClassroomId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<Submission>(submission =>
        {
            submission.Property(s => s.Status).HasConversion<string>().HasMaxLength(20);
            submission.Property(s => s.ReadFirstName).HasMaxLength(PupilName.MaxPartLength);
            submission.Property(s => s.ReadLastName).HasMaxLength(PupilName.MaxPartLength);
            // Not the default for an optional pupil, but a deleted pupil must leave no copy behind.
            submission.HasOne(s => s.Student).WithMany(s => s.Submissions).HasForeignKey(s => s.StudentId).OnDelete(DeleteBehavior.Cascade);
            submission.HasIndex(s => new { s.AssignmentId, s.StudentId }).IsUnique();
            submission.HasOne(s => s.Grading).WithOne(g => g.Submission).HasForeignKey<CopyGrading>(g => g.SubmissionId).OnDelete(DeleteBehavior.Cascade);
        });
        builder.Entity<SubmissionPage>(page =>
        {
            page.Property(p => p.StorageKey).HasMaxLength(100);
            page.Property(p => p.ContentType).HasMaxLength(50);
            page.HasIndex(p => new { p.SubmissionId, p.Number }).IsUnique();
            page.Property(p => p.ReadingStatus).HasConversion<string>().HasMaxLength(20);
            page.HasIndex(p => new { p.ReadingStatus, p.ReadAfterUtc });
            page.HasOne(p => p.Reading).WithOne().HasForeignKey<PageReading>(r => r.PageId).OnDelete(DeleteBehavior.Cascade);
        });
        builder.Entity<PageReading>().HasKey(r => r.PageId);
        builder.Entity<CopyGrading>().HasKey(g => g.SubmissionId);
        builder.Entity<AiCharge>(charge =>
        {
            charge.HasOne<ApplicationUser>().WithMany().HasForeignKey(c => c.TeacherId).OnDelete(DeleteBehavior.SetNull);
            charge.HasIndex(c => new { c.WeekStart, c.TeacherId });
        });
        builder.Entity<CreditGrant>(grant =>
        {
            grant.HasOne<ApplicationUser>().WithMany().HasForeignKey(g => g.TeacherId).OnDelete(DeleteBehavior.Cascade);
            grant.HasIndex(g => new { g.WeekStart, g.TeacherId });
        });
        builder.Entity<DemoTrial>(trial =>
        {
            trial.Property(t => t.Address).HasMaxLength(50);
            trial.HasOne<ApplicationUser>().WithOne().HasForeignKey<DemoTrial>(t => t.UserId).OnDelete(DeleteBehavior.SetNull);
        });
    }
}
