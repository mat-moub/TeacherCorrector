using TeacherCorrector.Api.Foundry;

namespace TeacherCorrector.Api.Grading;

/// <summary>Reads a text to dictate, with its punctuation: unlike a copy, it has no mistake to keep.</summary>
public interface ITextReader
{
    /// <summary>The text, one paragraph or one line at a time. Empty when nothing was read.</summary>
    /// <exception cref="HttpRequestException">The service did not give a usable answer.</exception>
    Task<string> ReadAsync(PagePhoto photo, CancellationToken ct);
}
