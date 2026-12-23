namespace TeacherCorrector.Api.Reading;

/// <summary>A word with the number of its line in the reading it comes from.</summary>
public sealed record LineWord(SeenWord Seen, int Line);

/// <summary>
/// A word may be missed by the main reader between the end of a line and the start of the next one. Only the second reader
/// saw it, and it does not tell where: this finds which of the two lines the word belongs to.
/// </summary>
public static class MissedWordLine
{
    /// <summary>Tells whether the missed word starts the next line, rather than ends the one before.</summary>
    /// <param name="missed">The word, as the second reader saw it.</param>
    /// <param name="before">The nearest word before it that both readers saw, as the second one saw it.</param>
    /// <param name="after">The nearest word after it that both readers saw, as the second one saw it.</param>
    /// <param name="lineEnd">Where the line before ends, for the main reader.</param>
    /// <param name="nextStart">The first word of the next line, for the main reader.</param>
    /// <param name="margin">Where the lines of the page start.</param>
    public static bool IsNext(LineWord missed, LineWord? before, LineWord? after, WordPlace? lineEnd, SeenWord nextStart, double? margin)
    {
        if (before?.Line != after?.Line)
        {
            if (missed.Line == after?.Line) return true;
            if (missed.Line == before?.Line) return false;
        }

        // The second reader sometimes joins the lines, or cuts them elsewhere: only the photo can tell.
        return IsHoleAtTheStart(missed.Seen.Text, lineEnd, nextStart, margin);
    }

    /// <summary>
    /// Where most lines of the page start. The middle one: a name or a mark in the margin does not move it. Null when the
    /// places are unknown.
    /// </summary>
    public static double? Margin(IEnumerable<IReadOnlyList<SeenWord>> lines)
    {
        var starts = lines.Where(l => l.Count > 0).Select(l => l[0].Place?.Left).OfType<double>().Order().ToList();
        return starts.Count == 0 ? null : starts[starts.Count / 2];
    }

    /// <summary>Lines start at the margin but end anywhere: only a hole at the start shows that a word is missing.</summary>
    private static bool IsHoleAtTheStart(string missed, WordPlace? lineEnd, SeenWord nextStart, double? margin)
    {
        if (lineEnd is null || nextStart.Place is not { } start) return false;
        // On a photo taken sideways, the next line is not below and back to the left.
        if (start.Top <= lineEnd.Top || start.Left >= lineEnd.Left) return false;
        var letterWidth = start.Width / nextStart.Text.Length;
        return start.Left - margin >= missed.Length * letterWidth;
    }
}
