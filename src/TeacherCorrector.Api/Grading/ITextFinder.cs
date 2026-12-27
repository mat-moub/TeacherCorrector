using TeacherCorrector.Api.Foundry;
using TeacherCorrector.Api.Reading;

namespace TeacherCorrector.Api.Grading;

/// <summary>Finds the text to dictate on the photo of a book, a newspaper, a sheet or a notebook.</summary>
public interface ITextFinder
{
    /// <summary>The frames of the text, one for each column, in the order they are read. Empty when it is not found.</summary>
    /// <exception cref="HttpRequestException">A service did not give a usable answer.</exception>
    Task<IReadOnlyList<WordPlace>> FindAsync(PagePhoto photo, CancellationToken ct);
}
