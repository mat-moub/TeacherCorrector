namespace TeacherCorrector.Api.Reading;

/// <summary>A word and its place on the page, upright. Y is the middle of the word.</summary>
public sealed record UprightWord(SeenWord Seen, double Left, double Right, double Y, double Height);

/// <summary>Puts scattered words back into lines: on a handwritten page the reader returns them in pieces.</summary>
public static class LineAssembler
{
    /// <summary>How far a word may sit above or below its left neighbour, compared to the usual word height.</summary>
    private const double LineTolerance = 0.5;
    private const string ClosingPunctuation = ",.;:!?…";

    public static IReadOnlyList<IReadOnlyList<SeenWord>> Assemble(IReadOnlyCollection<UprightWord> words)
    {
        if (words.Count == 0) return [];
        var tolerance = words.Select(w => w.Height).Order().ElementAt(words.Count / 2) * LineTolerance;
        var lines = new List<List<UprightWord>>();
        foreach (var word in words.OrderBy(w => w.Left))
        {
            // Compared to the nearest word on the left, not to the whole line, so that a slanting line stays in one piece.
            var line = lines.Where(l => IsNext(l[^1], word, tolerance)).MinBy(l => Math.Abs(l[^1].Y - word.Y));
            if (line is null) lines.Add([word]);
            else line.Add(word);
        }

        return [.. lines.OrderBy(l => l.Average(w => w.Y)).Select(l => JoinPunctuation(l.Select(w => w.Seen)))];
    }

    private static bool IsNext(UprightWord previous, UprightWord word, double tolerance) =>
        Math.Abs(previous.Y - word.Y) < tolerance && previous.Right < (word.Left + word.Right) / 2;

    /// <summary>A lone comma or full stop belongs to the word before it.</summary>
    private static List<SeenWord> JoinPunctuation(IEnumerable<SeenWord> words)
    {
        var joined = new List<SeenWord>();
        foreach (var word in words)
        {
            if (joined.Count > 0 && word.Text.All(ClosingPunctuation.Contains)) joined[^1] = Join(joined[^1], word);
            else joined.Add(word);
        }

        return joined;
    }

    private static SeenWord Join(SeenWord word, SeenWord punctuation) =>
        new(word.Text + punctuation.Text, punctuation.Place is { } place ? word.Place?.Union(place) : word.Place);
}
