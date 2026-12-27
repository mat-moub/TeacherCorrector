using TeacherCorrector.Api.Foundry;

namespace TeacherCorrector.Api.Reading;

/// <summary>A line of a maths page.</summary>
/// <param name="Label">The number of the exercise and the letter of the question ("2a"). Empty when the page gives none.</param>
/// <param name="IsQuestion">False for what is around the questions: name, date, instructions, example.</param>
/// <param name="Place">Null when the reader does not tell where the line is.</param>
public sealed record MathsLine(string Label, string Text, bool IsQuestion, WordPlace? Place = null);

/// <param name="Name">Null when no name is written on the page.</param>
public sealed record MathsPage(PupilName? Name, IReadOnlyList<MathsLine> Lines);

/// <summary>
/// Reads the questions of a maths page with the pupil's answers, exactly as they are written. It must never be told the
/// right answers: it would read them.
/// </summary>
public interface IMathsReader
{
    /// <summary>Reads one page.</summary>
    /// <exception cref="HttpRequestException">The service did not give a usable answer.</exception>
    Task<MathsPage> ReadAsync(PagePhoto photo, CancellationToken ct);
}
