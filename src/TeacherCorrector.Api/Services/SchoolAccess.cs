using Microsoft.EntityFrameworkCore;
using TeacherCorrector.Api.Auth;
using TeacherCorrector.Api.Data;

namespace TeacherCorrector.Api.Services;

/// <summary>
/// The single place that decides who sees what: a teacher reaches the classes they teach and everything in them,
/// an administrator reaches all of them. Every query on school data starts here.
/// </summary>
public sealed class SchoolAccess(AppDbContext db, ICurrentUser user)
{
    public IQueryable<Classroom> Classrooms
    {
        get
        {
            var (all, userId) = (user.IsAdministrator, user.Id);
            return db.Classrooms.Where(c => all || c.TeacherId == userId);
        }
    }

    public IQueryable<Student> Students
    {
        get
        {
            var (all, userId) = (user.IsAdministrator, user.Id);
            return db.Students.Where(s => all || s.Classroom!.TeacherId == userId);
        }
    }

    public IQueryable<Assignment> Assignments
    {
        get
        {
            var (all, userId) = (user.IsAdministrator, user.Id);
            return db.Assignments.Where(a => all || a.Classroom!.TeacherId == userId);
        }
    }

    public IQueryable<Submission> Submissions
    {
        get
        {
            var (all, userId) = (user.IsAdministrator, user.Id);
            return db.Submissions.Where(s => all || s.Assignment!.Classroom!.TeacherId == userId);
        }
    }

    public IQueryable<SubmissionPage> Pages
    {
        get
        {
            var (all, userId) = (user.IsAdministrator, user.Id);
            return db.SubmissionPages.Where(p => all || p.Submission!.Assignment!.Classroom!.TeacherId == userId);
        }
    }

    public async Task<Classroom> ClassroomAsync(int id, CancellationToken ct) =>
        await Classrooms.SingleOrDefaultAsync(c => c.Id == id, ct) ?? throw SchoolException.NotFound();

    public async Task<Student> StudentAsync(int id, CancellationToken ct) =>
        await Students.SingleOrDefaultAsync(s => s.Id == id, ct) ?? throw SchoolException.NotFound();

    public async Task<Assignment> AssignmentAsync(int id, CancellationToken ct) =>
        await Assignments.SingleOrDefaultAsync(a => a.Id == id, ct) ?? throw SchoolException.NotFound();

    public async Task<SubmissionPage> PageAsync(int id, CancellationToken ct) =>
        await Pages.SingleOrDefaultAsync(p => p.Id == id, ct) ?? throw SchoolException.NotFound();
}
