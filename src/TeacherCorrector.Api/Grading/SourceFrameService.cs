using Microsoft.Extensions.Options;
using TeacherCorrector.Api.Auth;
using TeacherCorrector.Api.Foundry;
using TeacherCorrector.Api.Reading;

namespace TeacherCorrector.Api.Grading;

/// <summary>
/// Proposes what to read on the photo of a dictated text or of an answer key. The teacher sees the frames, changes them if
/// needed, and only then has them read.
/// </summary>
public sealed class SourceFrameService(TextProposals proposals, ITextFinder texts, MathsZoning zoning, ICurrentUser user, IOptions<FoundryOptions> options)
{
    /// <summary>Around a text: less than the space between two columns, or between two lines.</summary>
    private const double TextMargin = 0.006;

    private const string NotFound = "Les cadres n'ont pas pu être trouvés. Placez-les vous-même.";

    /// <summary>One frame for each column of the dictated text. None when it is not found.</summary>
    /// <param name="openPhoto">Opens the photo at its start, as a seekable stream. The photo is not kept.</param>
    public Task<IReadOnlyList<SourceFrame>> FindTextAsync(Func<Stream> openPhoto, CancellationToken ct) =>
        FindAsync(openPhoto, async (photo, limit) => [.. (await texts.FindAsync(photo, limit)).Select(place => new SourceFrame(SourceFrameKind.Text, place.Widen(TextMargin, TextMargin)))], ct);

    /// <summary>The worksheets and the answers around them. The drawings, the name and the pieces of other sheets stay out.</summary>
    /// <param name="openPhoto">Opens the photo at its start, as a seekable stream. The photo is not kept.</param>
    public Task<IReadOnlyList<SourceFrame>> FindExercisesAsync(Func<Stream> openPhoto, CancellationToken ct) =>
        FindAsync(openPhoto, async (photo, limit) => [.. (await zoning.FindAsync(photo, limit)).Where(zone => zone.IsRead).Select(zone => new SourceFrame(KindOf(zone), MathsZoning.WithMargins(zone)))], ct);

    private static SourceFrameKind KindOf(PageZone zone) => zone.Kind switch
    {
        ZoneKind.BlankSheet => SourceFrameKind.Questions,
        ZoneKind.FilledSheet => SourceFrameKind.AnsweredQuestions,
        _ => SourceFrameKind.Answers
    };

    private async Task<IReadOnlyList<SourceFrame>> FindAsync(Func<Stream> openPhoto, Func<PagePhoto, CancellationToken, Task<IReadOnlyList<SourceFrame>>> find, CancellationToken ct)
    {
        proposals.CheckConfigured();
        var photo = await proposals.CheckAsync(openPhoto, ct);

        // No assignment here: the person asking pays.
        return await proposals.AskAsync(user.Id, limit => find(photo, limit), options.Value.ReadingTimeoutSeconds, ct, NotFound);
    }
}
