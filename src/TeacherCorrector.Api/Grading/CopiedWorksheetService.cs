using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TeacherCorrector.Api.Data;
using TeacherCorrector.Api.Foundry;
using TeacherCorrector.Api.Reading;
using TeacherCorrector.Api.Services;

namespace TeacherCorrector.Api.Grading;

/// <summary>
/// Proposes the expected answers from the worksheets that pupils glued on their copies, or answered on: the teacher then has
/// nothing to photograph. As with a photo, they are read over before they are saved.
/// </summary>
public sealed class CopiedWorksheetService(SchoolAccess access, TextProposals proposals, IPageStore store, MathsZoning zoning, IExerciseReader reader, IOptions<FoundryOptions> options)
{
    /// <summary>Of an assignment. More groups are pages misread, or pupils who copied the calculations wrongly.</summary>
    private const int MaxSheets = 4;

    /// <summary>Another copy is tried when the worksheet is not on the first one.</summary>
    private const int MaxCopies = 2;

    /// <summary>One draft for each worksheet.</summary>
    public async Task<IReadOnlyList<AnswerKeyDraft>> FindAsync(int assignmentId, CancellationToken ct)
    {
        proposals.CheckConfigured();
        var assignment = await access.AssignmentAsync(assignmentId, ct);
        if (assignment.Kind != AssignmentKind.Maths) throw SchoolException.Conflict("Seules les fiches d'un devoir de maths peuvent être retrouvées sur les copies.");
        var pages = await access.Pages.Where(p => p.Submission!.AssignmentId == assignmentId && p.Reading != null).OrderBy(p => p.Id)
            .Select(p => new { p.StorageKey, p.ContentType, p.Reading!.Lines }).ToListAsync(ct);
        if (pages.Count == 0) throw SchoolException.Conflict("Aucune copie de ce devoir n'est encore lue. Réessayez quand la lecture sera terminée.");
        var teacherId = await access.Assignments.Where(a => a.Id == assignmentId).Select(a => a.Classroom!.TeacherId).SingleAsync(ct);

        var drafts = new List<AnswerKeyDraft>();
        foreach (var copies in WorksheetCopies.Group(pages.Select(p => (new PagePhoto(() => store.OpenRead(p.StorageKey), p.ContentType), p.Lines))).Take(MaxSheets))
        {
            // One after the other: the photos of several copies would fill the memory of the server.
            var draft = await proposals.AskAsync(teacherId, limit => ReadAsync(copies, limit), options.Value.ReadingTimeoutSeconds, ct);
            if (draft is not null && !drafts.Exists(other => WorksheetCopies.IsSame(other.Text, draft.Text))) drafts.Add(draft);
        }

        return drafts.Count > 0 ? drafts : throw SchoolException.Conflict("Aucune fiche n'a été trouvée sur les copies. Photographiez-la, ou écrivez les réponses attendues.");
    }

    /// <summary>Null when no copy shows its worksheet.</summary>
    private async Task<AnswerKeyDraft?> ReadAsync(IReadOnlyList<PagePhoto> copies, CancellationToken ct)
    {
        foreach (var copy in copies.Take(MaxCopies))
        {
            var lines = new List<ExerciseLine>();
            foreach (var sheet in SheetsOf(await zoning.CutAsync(copy, ct))) lines.AddRange(await reader.ReadAsync(sheet.Photo, ct));
            var draft = AnswerKeyDraft.Write(lines);
            if (draft.Questions.Count > 0) return draft;
        }

        return null;
    }

    /// <summary>The blank worksheets, on which nothing hides the questions, otherwise those the pupil answered on.</summary>
    private static List<ZonePhoto> SheetsOf(ZonedPhoto page)
    {
        List<ZonePhoto> blank = [.. page.Zones.Where(z => z.Zone.Kind == ZoneKind.BlankSheet)];
        return blank.Count > 0 ? blank : [.. page.Zones.Where(z => z.Zone.Kind == ZoneKind.FilledSheet)];
    }
}
