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

    /// <summary>Grades the copy anew with the worksheet the teacher chose. The care stays.</summary>
    public async Task<MathsGradingDto> ChooseSheetAsync(int assignmentId, int studentId, string name, CancellationToken ct)
    {
        var copy = await FindCopyAsync(assignmentId, studentId, ct);
        var grading = await gradings.FindOpenAsync(copy, ct);
        var sheet = Worksheet.Parse(copy.Assignment!.ReferenceText).SingleOrDefault(s => s.Name == name) ?? throw SchoolException.Invalid("Cette fiche n'existe pas dans le devoir.");
        Write(grading, Grade(copy.Assignment, ReadLines(await gradings.PagesAsync(copy, ct)), new(sheet, true)));
        await db.SaveChangesAsync(ct);
        return ToDto(grading, copy.Assignment);
    }

    /// <summary>Forgets what the teacher changed: the next grading is prepared anew.</summary>
    public async Task RestartAsync(int assignmentId, int studentId, CancellationToken ct) =>
        await gradings.RestartAsync(await FindCopyAsync(assignmentId, studentId, ct), ct);

    /// <summary>Makes the score final, or opens it again.</summary>
    public async Task<MathsGradingDto> SetApprovalAsync(int assignmentId, int studentId, bool isApproved, CancellationToken ct)
    {
        var copy = await FindCopyAsync(assignmentId, studentId, ct);
        var grading = await gradings.FindAsync(copy, ct);
        if (isApproved) CheckDecided(GradedMaths.Parse(grading.Details));
        grading.IsApproved = isApproved;
        await db.SaveChangesAsync(ct);
        return ToDto(grading, copy.Assignment!);
    }

    private Task<Submission> FindCopyAsync(int assignmentId, int studentId, CancellationToken ct) =>
        gradings.FindCopyAsync(assignmentId, studentId, AssignmentKind.Maths, ct);

    private static void CheckDecided(GradedMaths maths)
    {
        if (!maths.IsSheetSure) throw SchoolException.Conflict("Dites d'abord quelle est la fiche de cette copie.");
        if (MathsScore.Counted(maths.Questions).Any(q => q.IsRight is null)) throw SchoolException.Conflict("Dites d'abord si chaque question est juste ou fausse.");
    }

    private static CopyGrading Prepare(Submission copy, List<SubmissionPage> pages)
    {
        var sheets = Worksheet.Parse(copy.Assignment!.ReferenceText);
        if (sheets.Count == 0) throw SchoolException.Conflict("Ajoutez d'abord les réponses attendues au devoir, une question par ligne : « 2a) 18/3 = 6 ».");
        var lines = ReadLines(pages);
        var choice = WorksheetSearch.Find(sheets, [.. pages.SelectMany(p => WorksheetSearch.Calculations(p.Reading!.Lines))], lines);
        var grading = new CopyGrading { SubmissionId = copy.Id, Details = "" };
        Write(grading, Grade(copy.Assignment, lines, choice));
        return grading;
    }

    private static IReadOnlyList<CopyLine> ReadLines(List<SubmissionPage> pages) => CopyLine.Read(pages.Select(p => (p.Id, p.Reading!.Lines)));

    private static GradedMaths Grade(Assignment assignment, IReadOnlyList<CopyLine> lines, WorksheetChoice choice)
    {
        var maths = MathsGrader.Grade(lines, choice.Sheet.Questions, assignment.AreStarsOptional) with { Sheet = choice.Sheet.Name, IsSheetSure = choice.IsSure };
        return MathsScore.Counted(maths.Questions).Any()
            ? maths
            : throw SchoolException.Conflict("Toutes les questions ont une étoile : décochez « facultatives » dans le devoir pour les compter.");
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
        return new(maths.Questions, maths.Outside, grading.Points, grading.Length, grading.HasCareBonus, CopyGradings.Score(assignment, grading.Points, grading.Length, grading.HasCareBonus), assignment.MaxScore, grading.IsApproved,
            maths.Sheet, maths.IsSheetSure, [.. Worksheet.Parse(assignment.ReferenceText).Select(sheet => sheet.Name).OfType<string>()]);
    }
}
