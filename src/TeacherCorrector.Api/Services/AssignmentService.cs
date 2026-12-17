using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TeacherCorrector.Api.Contracts;
using TeacherCorrector.Api.Data;
using TeacherCorrector.Api.Foundry;
using TeacherCorrector.Api.Grading;

namespace TeacherCorrector.Api.Services;

public sealed class AssignmentService(AppDbContext db, SchoolAccess access, SubmissionService submissions, GradingLock gradings, IOptions<FoundryOptions> foundry)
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
        var scores = await db.CopyGradings.Where(g => g.Submission!.AssignmentId == id)
            .Select(g => new { g.Submission!.StudentId, g.Points, g.Length, g.IsApproved })
            .ToDictionaryAsync(g => g.StudentId, g => new CopyScore(DictationScore.Score(g.Points, g.Length, assignment.MaxScore), g.IsApproved), ct);
        return new(summary, assignment.ReferenceText, [.. students.Select(s => ToCopy(s, received.GetValueOrDefault(s.Id), scores.GetValueOrDefault(s.Id)))]);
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
        var assignment = await access.AssignmentAsync(id, ct);
        var (kind, referenceText, maxScore) = (assignment.Kind, assignment.ReferenceText, assignment.MaxScore);
        Apply(assignment, request);

        // The copies were compared with another text.
        if (assignment.Kind != kind || assignment.ReferenceText != referenceText)
            await gradings.RemoveAsync(g => g.Submission!.AssignmentId == id, ct);
        else if (assignment.MaxScore != maxScore)
            await gradings.CheckAsync(g => g.Submission!.AssignmentId == id, ct);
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

    private CopyDto ToCopy(Student student, Submission? submission, CopyScore? score)
    {
        var reading = submission is null ? null : ReadingOf(submission.Pages);

        // With a page still to check, the score no longer stands for the whole copy.
        return new(student.Id, student.FirstName, student.LastName, submission?.Status, reading, reading == ReadingStatus.Checked ? score : null,
            [.. submission?.Pages.OrderBy(p => p.Number).Select(p => p.Id) ?? []]);
    }

    /// <summary>The page that is the furthest behind decides for the copy.</summary>
    private ReadingStatus? ReadingOf(List<SubmissionPage> pages)
    {
        if (pages.Exists(p => p.ReadingStatus == ReadingStatus.Pending)) return foundry.Value.IsConfigured ? ReadingStatus.Pending : null;
        if (pages.Exists(p => p.ReadingStatus == ReadingStatus.Failed)) return ReadingStatus.Failed;
        return pages.Exists(p => p.ReadingStatus == ReadingStatus.Done) ? ReadingStatus.Done : ReadingStatus.Checked;
    }

    private static IQueryable<AssignmentDto> Summarize(IQueryable<Assignment> assignments) =>
        assignments.Select(a => new AssignmentDto(a.Id, a.Title, a.Kind, a.GivenOn, a.MaxScore, a.ClassroomId, a.Classroom!.Name,
            a.Classroom.Students.Count, a.Submissions.Count));
}
