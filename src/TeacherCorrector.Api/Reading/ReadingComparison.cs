using System.Text.Json.Serialization;

namespace TeacherCorrector.Api.Reading;

/// <param name="Alternative">What the second reader saw instead, when it saw something.</param>
/// <param name="IsDoubtful">The two readers disagree: the teacher has to look at the photo.</param>
/// <param name="IsSetAside">Not part of the pupil's text (name, date, title, teacher's marks): kept to be put back, but never graded.</param>
/// <param name="Place">Unknown when the reader that tells the places did not see the word. Left out of the JSON then, so that a page read before places existed keeps the same text.</param>
/// <param name="WasDoubtful">The teacher settled the doubt. Kept, so that they find the word again while grading. Left out of the JSON when false, for the same reason.</param>
/// <param name="IsExtra">In maths, only the second reader saw it. It misreads more than the main one: a result does not rest on it alone.</param>
/// <param name="Zone">In maths, which zone of the page it was read in, counted in <see cref="Data.PageReading.Zones"/>. Null when no zone holds it.</param>
public sealed record ReadWord(string Text, string? Alternative, bool IsDoubtful, bool IsSetAside = false,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] WordPlace? Place = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] bool WasDoubtful = false,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] bool IsExtra = false,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] int? Zone = null)
{
    /// <summary>The word corrected by the teacher. What it replaces is kept, to be chosen again.</summary>
    public ReadWord Rewrite(string text) =>
        text == Text ? this : this with { Text = text, Alternative = Text };
}

/// <summary>
/// Compares two readings of one page. A reader that silently corrects a pupil's mistake is the worst failure here, and
/// two readers seldom correct the same one: a word is trusted only when both saw the same letters.
/// </summary>
public static class ReadingComparison
{
    /// <summary>
    /// Above it, two words share less than a third of their letters: the readers did not look at the same one. A mark "O"
    /// of the teacher must not take the place of a "Pour" that the main reader missed.
    /// </summary>
    private const double MaxPairCost = 1.6;

    /// <summary>The main reading with its doubtful words, completed with the words that only the second reader saw.</summary>
    public static IReadOnlyList<IReadOnlyList<ReadWord>> Compare(IReadOnlyList<IReadOnlyList<SeenWord>> main, IReadOnlyList<IReadOnlyList<SeenWord>> second)
    {
        var (mainWords, secondWords) = (Flatten(main), Flatten(second));
        string[] mainLetters = [.. mainWords.Select(Letters)], secondLetters = [.. secondWords.Select(Letters)];
        var pairs = SequenceAlignment.Align(mainLetters.Length, secondLetters.Length, (m, s) => PairCost(mainLetters[m], secondLetters[s]))
            .Select(p => new WordPair(p.Main is { } m ? mainWords[m] : null, p.Second is { } s ? secondWords[s] : null)).ToList();
        var missedWords = new MissedWordLine(main);
        var lines = main.Select(_ => new List<ReadWord>()).ToList();
        if (lines.Count == 0) lines.Add([]);

        var currentLine = 0;
        for (var i = 0; i < pairs.Count; i++)
        {
            currentLine = pairs[i].Main?.Line ?? FindLine(pairs, i, missedWords) ?? currentLine;
            lines[currentLine].Add(Judge(pairs[i].Main?.Seen, pairs[i].Second?.Seen.Text));
        }

        return [.. lines.Where(l => l.Count > 0)];
    }

    /// <summary>
    /// The line of a word that only the second reader saw. The words that both saw around it tell, not its neighbours: the
    /// main reader also sees the teacher's marks between two lines, and makes a line of them.
    /// </summary>
    private static int? FindLine(List<WordPair> pairs, int missed, MissedWordLine lines)
    {
        var before = pairs.Take(missed).LastOrDefault(p => p.IsSeenTwice);
        var after = pairs.Skip(missed + 1).FirstOrDefault(p => p.IsSeenTwice);
        if (before is null || after is null) return (before ?? after)?.Main!.Line;
        return lines.Find(pairs[missed].Second!, before, after);
    }

    private static List<LineWord> Flatten(IReadOnlyList<IReadOnlyList<SeenWord>> lines) =>
        [.. lines.SelectMany((line, number) => line.Select(word => new LineWord(word, number)))];

    private static string Letters(LineWord word) => WordDistance.Letters(word.Seen.Text);

    private static ReadWord Judge(SeenWord? main, string? second)
    {
        if (main is null) return new(second!, null, true);
        if (second is null) return new(main.Text, null, true, Place: main.Place);
        return WordDistance.Letters(main.Text) == WordDistance.Letters(second) ? new(main.Text, null, false, Place: main.Place) : new(main.Text, second, true, Place: main.Place);
    }

    private static double PairCost(string main, string second)
    {
        var cost = WordDistance.Cost(main, second);
        return cost > MaxPairCost ? double.PositiveInfinity : cost;
    }
}
