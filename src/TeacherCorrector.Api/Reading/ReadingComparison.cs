using System.Text.Json.Serialization;

namespace TeacherCorrector.Api.Reading;

/// <param name="Alternative">What the second reader saw instead, when it saw something.</param>
/// <param name="IsDoubtful">The two readers disagree: the teacher has to look at the photo.</param>
/// <param name="IsSetAside">Not part of the pupil's text (name, date, title, teacher's marks): kept to be put back, but never graded.</param>
/// <param name="Place">Unknown for a word that only the second reader saw. Left out of the JSON then, so that a page read before places existed keeps the same text.</param>
public sealed record ReadWord(string Text, string? Alternative, bool IsDoubtful, bool IsSetAside = false,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] WordPlace? Place = null);

/// <summary>
/// Compares two readings of one page. A reader that silently corrects a pupil's mistake is the worst failure here, and
/// two readers seldom correct the same one: a word is trusted only when both saw the same letters.
/// </summary>
public static class ReadingComparison
{
    private const double SkippedWordCost = 1;

    /// <summary>The main reading with its doubtful words, completed with the words that only the second reader saw.</summary>
    public static IReadOnlyList<IReadOnlyList<ReadWord>> Compare(IReadOnlyList<IReadOnlyList<SeenWord>> main, IReadOnlyList<IReadOnlyList<SeenWord>> second)
    {
        var mainWords = main.SelectMany((line, number) => line.Select(word => (Word: word, Line: number))).ToList();
        var secondWords = second.SelectMany(line => line).ToList();
        var lines = main.Select(_ => new List<ReadWord>()).ToList();
        if (lines.Count == 0) lines.Add([]);

        var currentLine = 0;
        foreach (var (mainIndex, secondIndex) in Align([.. mainWords.Select(w => WordDistance.Letters(w.Word.Text))], [.. secondWords.Select(w => WordDistance.Letters(w.Text))]))
        {
            if (mainIndex is { } index) currentLine = mainWords[index].Line;
            lines[currentLine].Add(Judge(mainIndex is { } m ? mainWords[m].Word : null, secondIndex is { } s ? secondWords[s].Text : null));
        }

        return [.. lines.Where(l => l.Count > 0)];
    }

    private static ReadWord Judge(SeenWord? main, string? second)
    {
        if (main is null) return new(second!, null, true);
        if (second is null) return new(main.Text, null, true, Place: main.Place);
        return WordDistance.Letters(main.Text) == WordDistance.Letters(second) ? new(main.Text, null, false, Place: main.Place) : new(main.Text, second, true, Place: main.Place);
    }

    /// <summary>Pairs the words of the two readings in order, at the lowest total cost.</summary>
    private static List<(int? Main, int? Second)> Align(string[] main, string[] second)
    {
        var costs = new double[main.Length + 1, second.Length + 1];
        for (var i = 0; i <= main.Length; i++)
        {
            for (var j = 0; j <= second.Length; j++)
            {
                if (i == 0 || j == 0) costs[i, j] = (i + j) * SkippedWordCost;
                else costs[i, j] = Math.Min(costs[i - 1, j - 1] + WordDistance.Cost(main[i - 1], second[j - 1]), Math.Min(costs[i - 1, j], costs[i, j - 1]) + SkippedWordCost);
            }
        }

        return WalkBack(costs, main, second);
    }

    private static List<(int? Main, int? Second)> WalkBack(double[,] costs, string[] main, string[] second)
    {
        var pairs = new List<(int? Main, int? Second)>();
        var (i, j) = (main.Length, second.Length);
        while (i > 0 || j > 0)
        {
            var skipMain = i > 0 ? costs[i - 1, j] + SkippedWordCost : double.MaxValue;
            var skipSecond = j > 0 ? costs[i, j - 1] + SkippedWordCost : double.MaxValue;
            if (costs[i, j] < Math.Min(skipMain, skipSecond)) pairs.Add((--i, --j));
            else if (skipMain <= skipSecond) pairs.Add((--i, null));
            else pairs.Add((null, --j));
        }

        pairs.Reverse();
        return pairs;
    }
}
