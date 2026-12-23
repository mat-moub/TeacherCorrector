using TeacherCorrector.Api.Foundry;

namespace TeacherCorrector.Api.Reading;

/// <param name="Place">Null when the reader does not tell where the word is.</param>
public sealed record SeenWord(string Text, WordPlace? Place = null);

/// <summary>
/// Reads the words of a page, line by line from top to bottom, exactly as the pupil wrote them. Throws
/// <see cref="HttpRequestException"/> when the reading fails, and never puts the text of the page in the message.
/// </summary>
public interface IPageReader
{
    Task<IReadOnlyList<IReadOnlyList<SeenWord>>> ReadAsync(PagePhoto photo, CancellationToken ct);
}
