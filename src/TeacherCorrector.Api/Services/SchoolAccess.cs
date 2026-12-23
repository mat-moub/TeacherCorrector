using Microsoft.EntityFrameworkCore;
using TeacherCorrector.Api.Auth;
using TeacherCorrector.Api.Data;

namespace TeacherCorrector.Api.Services;

/// <summary>
/// The single place that decides who sees what: a teacher reaches the classes they teach, the head of a school those of
/// its teachers too, with everything in them. Nobody else does, the administrator included. Every query on school data
/// starts here.
/// </summary>
public sealed class SchoolAccess(AppDbContext db, ICurrentUser user)
{
    /// <summary>The rule itself. Everything else is reached through its class.</summary>
    public IQueryable<Classroom> Classrooms
    {
        get
        {
            var userId = user.Id;
            return db.Classrooms.Where(c => c.TeacherId == userId || c.Teacher!.School!.HeadId == userId);
        }
    }

    public IQueryable<Student> Students => db.Students.Where(s => Classrooms.Any(c => c.Id == s.ClassroomId));

    public IQueryable<Assignment> Assignments => db.Assignments.Where(a => Classrooms.Any(c => c.Id == a.ClassroomId));

    public IQueryable<Submission> Submissions => db.Submissions.Where(s => Classrooms.Any(c => c.Id == s.Assignment!.ClassroomId));

    public IQueryable<SubmissionPage> Pages => db.SubmissionPages.Where(p => Classrooms.Any(c => c.Id == p.Submission!.Assignment!.ClassroomId));

    /// <summary>The school headed by the person asking. Empty for the others.</summary>
    public IQueryable<School> HeadedSchools
    {
        get
        {
            var userId = user.Id;
            return db.Schools.Where(s => s.HeadId == userId);
        }
    }

    /// <summary>The teachers of that school, its head among them.</summary>
    public IQueryable<ApplicationUser> Teachers => db.Users.Where(u => HeadedSchools.Any(s => s.Id == u.SchoolId));

    public async Task<Classroom> ClassroomAsync(int id, CancellationToken ct) =>
        await Classrooms.SingleOrDefaultAsync(c => c.Id == id, ct) ?? throw SchoolException.NotFound();

    public async Task<Student> StudentAsync(int id, CancellationToken ct) =>
        await Students.SingleOrDefaultAsync(s => s.Id == id, ct) ?? throw SchoolException.NotFound();

    public async Task<Assignment> AssignmentAsync(int id, CancellationToken ct) =>
        await Assignments.SingleOrDefaultAsync(a => a.Id == id, ct) ?? throw SchoolException.NotFound();

    public async Task<SubmissionPage> PageAsync(int id, CancellationToken ct) =>
        await Pages.SingleOrDefaultAsync(p => p.Id == id, ct) ?? throw SchoolException.NotFound();
}
