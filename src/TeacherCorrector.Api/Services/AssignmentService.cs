using Microsoft.EntityFrameworkCore;
using TeacherCorrector.Api.Contracts;
using TeacherCorrector.Api.Data;

namespace TeacherCorrector.Api.Services;

public sealed class AssignmentService(AppDbContext db, SchoolAccess access, SubmissionService submissions)
{
    public Task<List<AssignmentDto>> ListAsync(CancellationToken ct) =>
        Summarize(access.Assignments.OrderByDescending(a => a.GivenOn).ThenByDescending(a => a.Id)).ToListAsync(ct);

    /// <summary>The assignment with every student of the class, whether or not their copy has arrived.</summary>
    public async Task<AssignmentDetailDto> GetAsync(int id, CancellationToken ct)
    {
        var assignment = await access.AssignmentAsync(id, ct);
        var summary = await Summarize(db.Assignments.Where(a => a.Id == id)).SingleAsync(ct);
        var students = await db.Students.Where(s => s.ClassroomId == assignment.ClassroomId)
            .OrderBy(s => s.LastName).ThenBy(s => s.FirstName).ThenBy(s => s.Id).ToListAsync(ct);
        var received = await db.Submissions.Include(s => s.Pages).Where(s => s.AssignmentId == id).ToDictionaryAsync(s => s.StudentId, ct);
        return new(summary, assignment.ReferenceText, [.. students.Select(s => ToCopy(s, received.GetValueOrDefault(s.Id)))]);
    }

    public async Task<int> CreateAsync(AssignmentRequest request, CancellationToken ct)
    {
        var classroom = await access.ClassroomAsync(request.ClassroomId, ct);
        var assignment = new Assignment { Title = request.Title, ClassroomId = classroom.Id };
        Apply(assignment, request);
        db.Assignments.Add(assignment);
        await db.SaveChangesAsync(ct);
        return assignment.Id;
    }

    public async Task UpdateAsync(int id, AssignmentRequest request, CancellationToken ct)
    {
        Apply(await access.AssignmentAsync(id, ct), request);
        await db.SaveChangesAsync(ct);
    }

    /// <summary>Removes the assignment with its copies and photos.</summary>
    public async Task DeleteAsync(int id, CancellationToken ct)
    {
        var assignment = await access.AssignmentAsync(id, ct);
        db.Assignments.Remove(assignment);
        await submissions.SaveDeletionAsync(s => s.AssignmentId == id, ct);
    }

    private static void Apply(Assignment assignment, AssignmentRequest request)
    {
        assignment.Title = request.Title.Trim();
        assignment.Kind = request.Kind;
        assignment.GivenOn = request.GivenOn;
        assignment.ReferenceText = request.ReferenceText?.Trim() ?? string.Empty;
        assignment.MaxScore = request.MaxScore;
    }

    private static CopyDto ToCopy(Student student, Submission? submission) =>
        new(student.Id, student.FirstName, student.LastName, submission?.Status,
            [.. submission?.Pages.OrderBy(p => p.Number).Select(p => p.Id) ?? []]);

    private static IQueryable<AssignmentDto> Summarize(IQueryable<Assignment> assignments) =>
        assignments.Select(a => new AssignmentDto(a.Id, a.Title, a.Kind, a.GivenOn, a.MaxScore, a.ClassroomId, a.Classroom!.Name,
            a.Classroom.Students.Count, a.Submissions.Count));
}
