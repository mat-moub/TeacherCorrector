using TeacherCorrector.Api.Contracts;
using TeacherCorrector.Api.Data;
using TeacherCorrector.Api.Services;

namespace TeacherCorrector.Api.Grading;

/// <summary>Proposes the grading of a maths copy, by computing alone, then keeps what the teacher changes in it.</summary>
public sealed class MathsGradingService(AppDbContext db, CopyGradings gradings)
{
    /// <summary>The grading of a copy, prepared the first time.</summary>
    public async Task<MathsGradingDto> ProposeAsync(int assignmentId, int studentId, CancellationToken ct)
    {
        var copy = await FindCopyAsync(assignmentId, studentId, ct);
        return ToDto(await gradings.FindOrStartAsync(copy, pages => Prepare(copy, pages), ct), copy.Assignment!);
    }

    /// <summary>Keeps the care and the questions the teacher decided.</summary>
    public async Task<MathsGradingDto> SaveAsync(int assignmentId, int studentId, MathsGradingRequest request, CancellationToken ct)
    {
        var copy = await FindCopyAsync(assignmentId, studentId, ct);
        var grading = await gradings.FindOpenAsync(copy, ct);
        var maths = GradedMaths.Parse(grading.Details);
        if (request.Questions.Any(c => !maths.Questions.Any(q => q.Label == c.Label))) throw SchoolException.Invalid("Cette question n'existe pas dans le devoir.");

        var decided = request.Questions.GroupBy(c => c.Label).ToDictionary(c => c.Key, c => c.Last().IsRight);
        grading.HasCareBonus = request.HasCareBonus;
        Write(grading, maths with { Questions = [.. maths.Questions.Select(q => decided.TryGetValue(q.Label, out var isRight) ? q with { IsRight = isRight } : q)] });
        await db.SaveChangesAsync(ct);
        return ToDto(grading, copy.Assignment!);
    }

    /// <summary>Forgets what the teacher changed: the next grading is prepared anew.</summary>
    public async Task RestartAsync(int assignmentId, int studentId, CancellationToken ct) =>
        await gradings.RestartAsync(await FindCopyAsync(assignmentId, studentId, ct), ct);

    /// <summary>Makes the score final, or opens it again.</summary>
    public async Task<MathsGradingDto> SetApprovalAsync(int assignmentId, int studentId, bool isApproved, CancellationToken ct)
    {
        var copy = await FindCopyAsync(assignmentId, studentId, ct);
        var grading = await gradings.FindAsync(copy, ct);
        if (isApproved && MathsScore.Counted(GradedMaths.Parse(grading.Details).Questions).Any(q => q.IsRight is null))
            throw SchoolException.Conflict("Dites d'abord si chaque question est juste ou fausse.");
        grading.IsApproved = isApproved;
        await db.SaveChangesAsync(ct);
        return ToDto(grading, copy.Assignment!);
    }

    private Task<Submission> FindCopyAsync(int assignmentId, int studentId, CancellationToken ct) =>
        gradings.FindCopyAsync(assignmentId, studentId, AssignmentKind.Maths, ct);

    private static CopyGrading Prepare(Submission copy, List<SubmissionPage> pages)
    {
        var key = AnswerKey.Parse(copy.Assignment!.ReferenceText);
        if (key.Count == 0) throw SchoolException.Conflict("Ajoutez d'abord les réponses attendues au devoir, une question par ligne : « 2a) 18/3 = 6 ».");
        var maths = MathsGrader.Grade(pages.Select(p => (p.Id, p.Reading!.Lines)), key, copy.Assignment.AreStarsOptional);
        if (!MathsScore.Counted(maths.Questions).Any()) throw SchoolException.Conflict("Toutes les questions ont une étoile : décochez « facultatives » dans le devoir pour les compter.");
        var grading = new CopyGrading { SubmissionId = copy.Id, Details = "" };
        Write(grading, maths);
        return grading;
    }

    private static void Write(CopyGrading grading, GradedMaths maths)
    {
        var counted = MathsScore.Counted(maths.Questions).ToList();
        grading.Details = maths.Format();
        grading.Length = counted.Count;
        grading.Points = counted.Count(q => q.IsRight == true);
    }

    private static MathsGradingDto ToDto(CopyGrading grading, Assignment assignment)
    {
        var maths = GradedMaths.Parse(grading.Details);
        return new(maths.Questions, maths.Outside, grading.Points, grading.Length, grading.HasCareBonus, CopyGradings.Score(assignment, grading.Points, grading.Length, grading.HasCareBonus), assignment.MaxScore, grading.IsApproved);
    }
}
