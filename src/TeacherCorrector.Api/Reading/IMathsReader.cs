using TeacherCorrector.Api.Foundry;

namespace TeacherCorrector.Api.Reading;

/// <summary>A line of a maths page.</summary>
/// <param name="Label">The number of the exercise and the letter of the question ("2a"). Empty when the page gives none.</param>
/// <param name="IsQuestion">False for what is around the questions: name, date, instructions, example.</param>
/// <param name="Zone">The number of the zone it was read in. The reader itself does not know it.</param>
public sealed record MathsLine(string Label, string Text, bool IsQuestion, int? Zone = null);

/// <param name="Name">Null when no name is written on the page.</param>
public sealed record MathsPage(PupilName? Name, IReadOnlyList<MathsLine> Lines)
{
    /// <summary>The lines once it is known which zone of the copy was read.</summary>
    /// <param name="zone">What was read.</param>
    /// <param name="number">Its number on the page.</param>
    public IEnumerable<MathsLine> In(PageZone zone, int number) =>
        Lines.Select(line => line with { Label = MathsLabel.Complete(line.Label, zone.Exercise), IsQuestion = line.IsQuestion && zone.IsWork, Zone = number });
}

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
