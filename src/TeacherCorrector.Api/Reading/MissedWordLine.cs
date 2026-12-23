namespace TeacherCorrector.Api.Reading;

/// <summary>A word with the number of its line in the reading it comes from.</summary>
public sealed record LineWord(SeenWord Seen, int Line);

/// <summary>A word of the page as each reader saw it, null for the one that missed it.</summary>
public sealed record WordPair(LineWord? Main, LineWord? Second)
{
    public bool IsSeenTwice => Main is not null && Second is not null;
}

/// <summary>
/// A word may be missed by the main reader between the end of a line and the start of another. Only the second reader saw
/// it, and it does not tell where: this finds which of the two lines the word belongs to.
/// </summary>
/// <param name="main">The lines of the main reader.</param>
public sealed class MissedWordLine(IReadOnlyList<IReadOnlyList<SeenWord>> main)
{
    private readonly double? _margin = FindMargin(main);

    /// <summary>Finds the line of the main reading where the missed word goes.</summary>
    /// <param name="missed">The word, as the second reader saw it.</param>
    /// <param name="before">The nearest word before it that both readers saw.</param>
    /// <param name="after">The nearest word after it that both readers saw.</param>
    public int Find(LineWord missed, WordPair before, WordPair after)
    {
        var (lineBefore, lineAfter) = (before.Main!.Line, after.Main!.Line);
        if (before.Second!.Line != after.Second!.Line)
        {
            if (missed.Line == after.Second.Line) return lineAfter;
            if (missed.Line == before.Second.Line) return lineBefore;
        }

        // The second reader sometimes joins the lines, or cuts them elsewhere: only the photo can tell.
        return lineBefore != lineAfter && IsHoleAtTheStart(missed.Seen.Text, before.Main.Seen.Place, main[lineAfter][0]) ? lineAfter : lineBefore;
    }

    /// <summary>
    /// Where the text of the page starts: the middle one of the starts of the lines, each counted once per word, so that
    /// the short lines made of a name or of the teacher's marks do not move it. Null when the places are unknown.
    /// </summary>
    private static double? FindMargin(IReadOnlyList<IReadOnlyList<SeenWord>> lines)
    {
        var starts = lines.SelectMany(l => l.Select(_ => l[0].Place?.Left)).OfType<double>().Order().ToList();
        return starts.Count == 0 ? null : starts[starts.Count / 2];
    }

    /// <summary>Lines start at the margin but end anywhere: only a hole at the start shows that a word is missing.</summary>
    private bool IsHoleAtTheStart(string missed, WordPlace? lineBefore, SeenWord start)
    {
        if (lineBefore is null || start.Place is not { } place) return false;
        // On a photo taken sideways, the line is not below and back to the left.
        if (place.Top <= lineBefore.Top || place.Left >= lineBefore.Left) return false;
        var letterWidth = place.Width / start.Text.Length;
        return place.Left - _margin >= missed.Length * letterWidth;
    }
}
