using TeacherCorrector.Api.Reading;

namespace TeacherCorrector.Api.Grading;

/// <summary>
/// Finds the mistakes of a dictation by comparing the copy with the dictated text, at the lowest total cost. No AI here:
/// the same copy always gives the same mistakes.
/// </summary>
public static class DictationComparison
{
    private const double SkippedWordCost = 1;
    private const double SkippedMarkCost = 0.3;

    /// <summary>
    /// Skipping costs less for what is written around the dictation (title, notes) and for forgotten words, even a whole
    /// sentence: what the pupil wrote after the gap still has to be compared.
    /// </summary>
    private const double CheapSkipFactor = 0.5;

    /// <summary>Below an added and a forgotten word: a word written for another one is a single mistake.</summary>
    private const double ReplacedWordCost = 1.4;
    private const double ReplacedMarkCost = 0.4;

    /// <summary>Added when one word answers two ("quatorzan" for "quatorze ans"), so that plain pairs are preferred.</summary>
    private const double JoinedWordsCost = 0.3;

    /// <summary>Above it, the letters are too different: a word was forgotten rather than joined to its neighbor.</summary>
    private const double JoinedWordsLimit = 0.8;

    /// <summary>How many words of the copy answer how many words of the text.</summary>
    private static readonly (int Written, int Expected)[] Steps = [(1, 1), (1, 2), (2, 1), (1, 0), (0, 1)];

    public static ComparedDictation Compare(IReadOnlyList<WrittenPart> copy, string reference)
    {
        string[] written = [.. copy.Select(p => p.Text)];
        string[] expected = [.. DictationText.Split(reference)];
        var (costs, steps) = Align(written, expected);
        var end = FindEnd(costs, written, expected);
        var (start, words) = WalkBack(steps, [.. copy], expected, end);
        return new([.. words.Select(w => w with { Mistake = FindMistake(w) })], [.. written[..start], .. written[end..]]);
    }

    private static (double[,] Costs, (int Written, int Expected)[,] Steps) Align(string[] written, string[] expected)
    {
        var costs = new double[written.Length + 1, expected.Length + 1];
        var steps = new (int, int)[written.Length + 1, expected.Length + 1];
        for (var i = 0; i <= written.Length; i++)
        {
            // Nothing of the text yet: what was written stands before the dictation.
            costs[i, 0] = written[..i].Sum(SkipCost) * CheapSkipFactor;
            for (var j = 1; j <= expected.Length; j++)
            {
                costs[i, j] = double.MaxValue;
                foreach (var step in Steps)
                {
                    if (step.Written > i || step.Expected > j) continue;
                    var cost = costs[i - step.Written, j - step.Expected]
                        + StepCost(written[(i - step.Written)..i], expected[(j - step.Expected)..j]);
                    if (cost < costs[i, j]) (costs[i, j], steps[i, j]) = (cost, step);
                }
            }
        }

        return (costs, steps);
    }

    private static double StepCost(string[] written, string[] expected)
    {
        if (written.Length == 0) return SkipCost(expected[0]) * CheapSkipFactor;
        if (expected.Length == 0) return SkipCost(written[0]);
        var marks = written.Concat(expected).Count(DictationText.IsMark);
        if (written.Length == 1 && expected.Length == 1)
        {
            if (marks == 1) return double.PositiveInfinity;
            if (marks == 2) return written[0] == expected[0] ? 0 : ReplacedMarkCost;
            return Math.Min(ReplacedWordCost, WordDistance.Cost(written[0], expected[0]));
        }

        var joined = WordDistance.Cost(LettersOf(written), LettersOf(expected));
        return marks > 0 || joined > JoinedWordsLimit ? double.PositiveInfinity : JoinedWordsCost + joined;
    }

    private static string LettersOf(string[] words) => string.Concat(words).Replace("'", "");

    private static double SkipCost(string part) => DictationText.IsMark(part) ? SkippedMarkCost : SkippedWordCost;

    /// <summary>Where the dictation stops on the copy. The longest one wins at equal cost.</summary>
    private static int FindEnd(double[,] costs, string[] written, string[] expected)
    {
        var (best, end) = (double.MaxValue, 0);
        var writtenLeft = written.Sum(SkipCost) * CheapSkipFactor;
        for (var i = 0; i <= written.Length; i++)
        {
            if (i > 0) writtenLeft -= SkipCost(written[i - 1]) * CheapSkipFactor;
            var cost = costs[i, expected.Length] + writtenLeft;
            if (cost <= best) (best, end) = (cost, i);
        }

        return end;
    }

    private static (int Start, List<GradedWord> Words) WalkBack((int Written, int Expected)[,] steps, WrittenPart[] written, string[] expected, int end)
    {
        var (i, j) = (end, expected.Length);
        var words = new List<GradedWord>();
        while (j > 0)
        {
            var step = steps[i, j];
            var parts = written[(i - step.Written)..i];
            words.Add(new(Join([.. parts.Select(p => p.Text)]), Join(expected[(j - step.Expected)..j]), null, WrittenPart.Join(parts), WrittenPart.JoinReadings(parts)));
            (i, j) = (i - step.Written, j - step.Expected);
        }

        words.Reverse();
        return (i, words);
    }

    private static string? Join(string[] parts) => parts.Length == 0 ? null : string.Join(' ', parts).Replace("' ", "'");

    /// <summary>Teachers report forgotten words and punctuation, but take no point away for them unless they choose to.</summary>
    private static Mistake? FindMistake(GradedWord word)
    {
        var (written, expected) = (word.Written, word.Expected);
        if (written == expected) return null;
        if (DictationText.IsMark(expected ?? written!)) return new(MistakeCategory.Punctuation, false);
        if (written is null) return new(MistakeCategory.Missing, false);
        if (expected is null) return new(MistakeCategory.Spelling, true);
        return new(string.Equals(written, expected, StringComparison.OrdinalIgnoreCase) ? MistakeCategory.Capital : null, true);
    }
}
