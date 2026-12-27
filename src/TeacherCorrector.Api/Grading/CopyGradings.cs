using Microsoft.EntityFrameworkCore;
using TeacherCorrector.Api.Data;
using TeacherCorrector.Api.Services;

namespace TeacherCorrector.Api.Grading;

/// <summary>Finds the copies to grade and keeps their gradings, whatever the kind of the assignment.</summary>
public sealed class CopyGradings(AppDbContext db, SchoolAccess access, GradingLock approved)
{
    /// <summary>A copy whose every page was approved: a score must not rest on a text nobody checked.</summary>
    public async Task<Submission> FindCopyAsync(int assignmentId, int studentId, AssignmentKind kind, CancellationToken ct)
    {
        var copy = await access.Submissions.Include(s => s.Assignment!.Classroom).Include(s => s.Pages)
            .SingleOrDefaultAsync(s => s.AssignmentId == assignmentId && s.StudentId == studentId, ct) ?? throw SchoolException.NotFound();
        if (copy.Assignment!.Kind != kind) throw SchoolException.Conflict("Le type de ce devoir a changé. Rechargez la page.");
        if (copy.Pages.Exists(p => p.ReadingStatus != ReadingStatus.Checked)) throw SchoolException.Conflict("Vérifiez d'abord la lecture de toutes les pages de cette copie.");
        return copy;
    }

    /// <summary>The pages of a copy with their text, in order.</summary>
    public Task<List<SubmissionPage>> PagesAsync(Submission copy, CancellationToken ct) =>
        db.SubmissionPages.Include(p => p.Reading).Where(p => p.SubmissionId == copy.Id).OrderBy(p => p.Number).ToListAsync(ct);

    public async Task<CopyGrading> FindAsync(Submission copy, CancellationToken ct) =>
        await db.CopyGradings.SingleOrDefaultAsync(g => g.SubmissionId == copy.Id, ct) ?? throw TextChanged();

    /// <summary>The grading of a copy to change it: an approved one is refused.</summary>
    public async Task<CopyGrading> FindOpenAsync(Submission copy, CancellationToken ct)
    {
        var grading = await FindAsync(copy, ct);
        return grading.IsApproved ? throw SchoolException.Conflict("Cette note est validée. Choisissez « Modifier la note » pour la changer.") : grading;
    }

    /// <summary>The grading of a copy, prepared the first time.</summary>
    public async Task<CopyGrading> FindOrStartAsync(Submission copy, Func<List<SubmissionPage>, CopyGrading> prepare, CancellationToken ct)
    {
        if (await db.CopyGradings.SingleOrDefaultAsync(g => g.SubmissionId == copy.Id, ct) is { } former) return former;
        var grading = prepare(await PagesAsync(copy, ct));
        db.CopyGradings.Add(grading);
        try
        {
            await db.SaveChangesAsync(ct);
            return grading;
        }
        catch (DbUpdateException)
        {
            // Asked twice at the same moment: the first grading saved is the good one.
            db.Entry(grading).State = EntityState.Detached;
            return await FindAsync(copy, ct);
        }
    }

    /// <summary>Forgets what the teacher changed in the grading: the next one is prepared anew. The checked text stays.</summary>
    public async Task RestartAsync(Submission copy, CancellationToken ct)
    {
        await approved.RemoveAsync(g => g.SubmissionId == copy.Id, ct);
        await db.SaveChangesAsync(ct);
    }

    /// <summary>The score of a copy, on the scale of its assignment, from the few values that do not require reading its text.</summary>
    public static decimal Score(Assignment assignment, int points, int length, bool hasCareBonus) => assignment.Kind switch
    {
        AssignmentKind.Maths => MathsScore.Score(points, length, hasCareBonus, assignment.MaxScore),
        // The care is already among the words earned.
        _ => DictationScore.Score(points, length, assignment.MaxScore)
    };

    public static SchoolException TextChanged() => SchoolException.Conflict("Le texte a changé depuis cette correction. Rechargez la page.");
}
