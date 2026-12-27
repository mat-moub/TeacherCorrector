using Microsoft.Extensions.Options;
using TeacherCorrector.Api.Auth;
using TeacherCorrector.Api.Foundry;
using TeacherCorrector.Api.Services;

namespace TeacherCorrector.Api.Grading;

/// <summary>Proposes the questions and the expected answers of a maths assignment. The teacher reads them over before they are saved.</summary>
public sealed class AnswerKeyService(TextProposals proposals, IExerciseReader reader, ICurrentUser user, IOptions<FoundryOptions> options)
{
    /// <param name="openPhoto">Opens the photo at its start, as a seekable stream. The photo is not kept.</param>
    public async Task<AnswerKeyDraft> ReadAsync(Func<Stream> openPhoto, CancellationToken ct)
    {
        proposals.CheckConfigured();
        var photo = await proposals.CheckAsync(openPhoto, ct);

        // No assignment here: the person asking pays.
        var lines = await proposals.AskAsync(user.Id, limit => reader.ReadAsync(photo, limit), options.Value.ReadingTimeoutSeconds, ct);
        var draft = AnswerKeyDraft.Write(lines);
        return draft.Questions.Count > 0
            ? draft
            : throw SchoolException.Invalid("Aucun calcul n'a été trouvé sur cette photo. Reprenez-la de plus près, bien à plat.");
    }
}
