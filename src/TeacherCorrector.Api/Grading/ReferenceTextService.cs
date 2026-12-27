using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TeacherCorrector.Api.Auth;
using TeacherCorrector.Api.Data;
using TeacherCorrector.Api.Foundry;
using TeacherCorrector.Api.Reading;
using TeacherCorrector.Api.Services;

namespace TeacherCorrector.Api.Grading;

/// <summary>Proposes the dictated text of an assignment. Every score rests on it, so the teacher reads it over before it is saved.</summary>
public sealed class ReferenceTextService(SchoolAccess access, TextProposals proposals, [FromKeyedServices(ReaderRole.Second)] IPageReader reader,
    ITextDeducer deducer, ICurrentUser user, IOptions<FoundryOptions> options)
{
    /// <summary>Enough to tell the text from the mistakes, without sending the whole class.</summary>
    private const int MaxCopies = 10;

    /// <summary>The text of a photographed page. The second reader is used alone: here, its habit of correcting mistakes helps.</summary>
    /// <param name="openPhoto">Opens the photo at its start, as a seekable stream. The photo is not kept.</param>
    public async Task<string> ReadAsync(Func<Stream> openPhoto, CancellationToken ct)
    {
        proposals.CheckConfigured();
        var photo = await proposals.CheckAsync(openPhoto, ct);
        // No assignment here: the person asking pays.
        var lines = await proposals.AskAsync(user.Id, limit => reader.ReadAsync(photo, limit), options.Value.ReadingTimeoutSeconds, ct);
        return lines.Count > 0
            ? string.Join('\n', lines.Select(line => string.Join(' ', line.Select(w => w.Text))))
            : throw SchoolException.Invalid("Aucun texte n'a été lu sur cette photo. Reprenez-la de plus près, bien à plat.");
    }

    /// <summary>The text that the pupils had to write, found by comparing their copies.</summary>
    public async Task<string> DeduceAsync(int assignmentId, CancellationToken ct)
    {
        proposals.CheckConfigured();
        var assignment = await access.AssignmentAsync(assignmentId, ct);
        if (assignment.Kind != AssignmentKind.Dictation) throw SchoolException.Conflict("Seul le texte d'une dictée peut être retrouvé à partir des copies.");
        var copies = await ReadCopiesAsync(assignmentId, ct);
        if (copies.Count == 0) throw SchoolException.Conflict("Aucune copie de ce devoir n'est encore lue. Réessayez quand la lecture sera terminée.");
        var teacherId = await access.Assignments.Where(a => a.Id == assignmentId).Select(a => a.Classroom!.TeacherId).SingleAsync(ct);
        return await proposals.AskAsync(teacherId, limit => deducer.DeduceAsync(copies, limit), options.Value.ChatTimeoutSeconds, ct);
    }

    /// <summary>The longest copies: they are the least likely to miss the end of the text.</summary>
    private async Task<List<string>> ReadCopiesAsync(int assignmentId, CancellationToken ct)
    {
        var pages = await access.Pages.Where(p => p.Submission!.AssignmentId == assignmentId && p.Reading != null)
            .OrderBy(p => p.Number).Select(p => new { p.SubmissionId, p.Reading!.Lines }).ToListAsync(ct);
        return [.. pages.GroupBy(p => p.SubmissionId, p => p.Lines).Select(ReadingText.PupilText).Where(text => text.Length > 0)
            .OrderByDescending(text => text.Length).Take(MaxCopies)];
    }
}
