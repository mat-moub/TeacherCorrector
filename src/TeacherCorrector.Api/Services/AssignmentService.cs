using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TeacherCorrector.Api.Contracts;
using TeacherCorrector.Api.Credits;
using TeacherCorrector.Api.Data;
using TeacherCorrector.Api.Foundry;
using TeacherCorrector.Api.Grading;
using TeacherCorrector.Api.Reading;

namespace TeacherCorrector.Api.Services;

public sealed class AssignmentService(AppDbContext db, SchoolAccess access, SubmissionService copies, GradingLock gradings, ClassResultService results,
    PageReadingService readings, CreditService credits, IOptions<FoundryOptions> foundry)
{
    public Task<List<AssignmentDto>> ListAsync(CancellationToken ct) =>
        Summarize(access.Assignments.OrderByDescending(a => a.GivenOn).ThenByDescending(a => a.Id)).ToListAsync(ct);

    /// <summary>The assignment with every student of the class, whether or not their copy has arrived.</summary>
    public async Task<AssignmentDetailDto> GetAsync(int id, CancellationToken ct)
    {
        var assignment = await access.AssignmentAsync(id, ct);
        var summary = await Summarize(db.Assignments.Where(a => a.Id == id)).SingleAsync(ct);
        var students = await db.Students.Where(s => s.ClassroomId == assignment.ClassroomId)
            .InClassOrder().ToListAsync(ct);
        var submissions = await db.Submissions.Include(s => s.Pages).Where(s => s.AssignmentId == id).OrderBy(s => s.Id).ToListAsync(ct);
        var received = submissions.Where(s => s.StudentId is not null).ToDictionary(s => s.StudentId!.Value);
        var scores = await db.CopyGradings.Where(g => g.Submission!.AssignmentId == id && g.Submission.StudentId != null)
            .Select(g => new { StudentId = g.Submission!.StudentId!.Value, g.Points, g.Length, g.HasCareBonus, g.IsApproved })
            .ToDictionaryAsync(g => g.StudentId, g => new CopyScore(CopyGradings.Score(assignment, g.Points, g.Length, g.HasCareBonus), g.IsApproved), ct);
        var withoutCopy = students.Where(s => !received.ContainsKey(s.Id)).ToList();
        return new(summary, assignment.ReferenceText, [.. students.Select(s => ToCopy(s, assignment.Kind, received.GetValueOrDefault(s.Id), scores.GetValueOrDefault(s.Id)))],
            [.. submissions.Where(s => s.StudentId is null).Select(s => ToUnassigned(s, withoutCopy))],
            await results.OfAssignmentAsync(assignment, ct), await IsReadingPausedAsync(assignment, submissions, ct),
            assignment.AreStarsOptional, assignment.Kind == AssignmentKind.Maths ? ListQuestions(assignment) : []);
    }

    public async Task<int> CreateAsync(AssignmentRequest request, CancellationToken ct)
    {
        var classroom = await access.OwnClassroomAsync(request.ClassroomId, ct);
        var assignment = new Assignment { Title = request.Title, ClassroomId = classroom.Id };
        Apply(assignment, request);
        db.Assignments.Add(assignment);
        await db.SaveChangesAsync(ct);
        return assignment.Id;
    }

    /// <summary>Changes the assignment. Another kind is read by other readers: the copies are then read again from the start.</summary>
    public Task UpdateAsync(int id, AssignmentRequest request, CancellationToken ct) => db.InTransactionAsync(
        async () =>
        {
            var assignment = await access.AssignmentAsync(id, ct);
            var (kind, reference, maxScore) = (assignment.Kind, Reference(assignment), assignment.MaxScore);

            // The copies of the example were never read: their text comes with them.
            if (request.Kind != kind) await access.OwnClassroomAsync(assignment.ClassroomId, ct);
            Apply(assignment, request);

            // The copies were compared with something else.
            if (assignment.Kind != kind || Reference(assignment) != reference)
                await gradings.RemoveAsync(g => g.Submission!.AssignmentId == id, ct);
            else if (assignment.MaxScore != maxScore)
                await gradings.CheckAsync(g => g.Submission!.AssignmentId == id, ct);
            await db.SaveChangesAsync(ct);
            if (assignment.Kind != kind) await readings.RestartAsync(id, ct);
        },
        ct);

    /// <summary>Removes the assignment with its copies and photos.</summary>
    public async Task DeleteAsync(int id, CancellationToken ct)
    {
        var assignment = await access.AssignmentAsync(id, ct);
        db.Assignments.Remove(assignment);
        await copies.SaveDeletionAsync(s => s.AssignmentId == id, ct);
    }

    private async Task<bool> IsReadingPausedAsync(Assignment assignment, List<Submission> submissions, CancellationToken ct)
    {
        if (!submissions.Exists(s => ReadingOf(s.Pages) == ReadingStatus.Pending)) return false;
        var teacherId = await db.Classrooms.Where(c => c.Id == assignment.ClassroomId).Select(c => c.TeacherId).SingleAsync(ct);
        return (await credits.BalanceAsync(teacherId, ct)).Remaining == 0;
    }

    /// <summary>What the copies are compared with.</summary>
    private static (string Text, bool AreStarsOptional) Reference(Assignment assignment) => (assignment.ReferenceText, assignment.AreStarsOptional);

    private static List<QuestionDto> ListQuestions(Assignment assignment) =>
        [.. Worksheet.Parse(assignment.ReferenceText).SelectMany(sheet => sheet.Questions.Select(q => new QuestionDto(sheet.Name, q.Label, q.IsStarred, q.IsDoubtful)))];

    private static void Apply(Assignment assignment, AssignmentRequest request)
    {
        assignment.Title = request.Title.Trim();
        assignment.Kind = request.Kind;
        assignment.GivenOn = request.GivenOn;
        assignment.ReferenceText = request.ReferenceText?.Trim() ?? string.Empty;
        assignment.MaxScore = request.MaxScore;
        assignment.AreStarsOptional = request.AreStarsOptional && request.Kind == AssignmentKind.Maths;
    }

    private CopyDto ToCopy(Student student, AssignmentKind kind, Submission? submission, CopyScore? score)
    {
        var reading = submission is null ? null : ReadingOf(submission.Pages);

        // With a page still to read or to check, the score no longer stands for the whole copy.
        return new(submission?.Id, student.Id, student.FirstName, student.LastName, submission?.Status, reading, CopyReading.IsReadyToGrade(kind, reading) ? score : null,
            submission is null ? [] : PageIds(submission));
    }

    private UnassignedCopyDto ToUnassigned(Submission submission, List<Student> withoutCopy)
    {
        var name = PupilName.From(submission.ReadFirstName, submission.ReadLastName);
        return new(submission.Id, name?.FirstName, name?.LastName, name is null ? null : PupilMatch.Find(name, withoutCopy).Student?.Id, ReadingOf(submission.Pages), PageIds(submission));
    }

    private static List<int> PageIds(Submission submission) => [.. submission.Pages.OrderBy(p => p.Number).Select(p => p.Id)];

    private ReadingStatus? ReadingOf(List<SubmissionPage> pages) => CopyReading.Of([.. pages.Select(p => p.ReadingStatus)], foundry.Value.IsConfigured);

    private static IQueryable<AssignmentDto> Summarize(IQueryable<Assignment> assignments) =>
        assignments.Select(a => new AssignmentDto(a.Id, a.Title, a.Kind, a.GivenOn, a.MaxScore, a.ClassroomId, a.Classroom!.Name,
            a.Classroom.Students.Count, a.Submissions.Count(s => s.StudentId != null), a.Classroom.IsExample));
}
