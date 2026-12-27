using Microsoft.Extensions.Options;
using TeacherCorrector.Api.Credits;
using TeacherCorrector.Api.Foundry;
using TeacherCorrector.Api.Services;

namespace TeacherCorrector.Api.Grading;

/// <summary>What every text proposed by AI needs: a reading set up, a real photo, credit, and an explained refusal when nothing came.</summary>
public sealed partial class TextProposals(PhotoCheck photos, CreditService credits, IOptions<FoundryOptions> options, ILogger<TextProposals> logger)
{
    private const string NotProposed = "Le texte n'a pas pu être proposé. Réessayez dans un instant, ou écrivez-le.";

    public void CheckConfigured()
    {
        if (!options.Value.IsConfigured) throw SchoolException.Conflict("La lecture automatique n'est pas configurée sur ce serveur.");
    }

    /// <summary>A photo that is only read. It is not kept.</summary>
    /// <param name="open">Opens the photo at its start, as a seekable stream.</param>
    public async Task<PagePhoto> CheckAsync(Func<Stream> open, CancellationToken ct)
    {
        await using var photo = open();
        return new(open, await photos.CheckAsync(photo, ct));
    }

    /// <param name="teacherId">Who pays.</param>
    /// <param name="ask">The calls.</param>
    /// <param name="seconds">The time they have.</param>
    /// <param name="ct">Cancelled with the request.</param>
    /// <param name="refusal">What the teacher is told without an answer.</param>
    public Task<T> AskAsync<T>(string teacherId, Func<CancellationToken, Task<T>> ask, int seconds, CancellationToken ct, string refusal = NotProposed) =>
        credits.SpendAsync(teacherId, () => AnswerAsync(ask, seconds, refusal, ct), ct);

    private async Task<T> AnswerAsync<T>(Func<CancellationToken, Task<T>> ask, int seconds, string refusal, CancellationToken ct)
    {
        try
        {
            return await FoundryCall.LimitAsync(ask, seconds, ct);
        }
        catch (Exception e) when (FoundryCall.IsUnanswered(e, ct))
        {
            LogNotProposed(e.GetType().Name, (e as HttpRequestException)?.StatusCode);
            throw SchoolException.Unavailable(refusal);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "A text could not be proposed: {Error} ({Status})")]
    private partial void LogNotProposed(string error, System.Net.HttpStatusCode? status);
}
