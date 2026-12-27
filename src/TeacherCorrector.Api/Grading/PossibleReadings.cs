using TeacherCorrector.Api.Reading;

namespace TeacherCorrector.Api.Grading;

/// <summary>What some words may say, where the two readers disagree.</summary>
public static class PossibleReadings
{
    /// <summary>With more of them, the doubts are only looked at one by one: each doubles their number.</summary>
    private const int MaxReadings = 1024;

    private const string Equal = "=";

    /// <summary>What each group of words of a line may say, what the main reader read first. Empty when it may be nothing.</summary>
    public static IReadOnlyList<IReadOnlyList<string>> Of(IReadOnlyList<ReadWord> words)
    {
        var groups = new List<IReadOnlyList<string>>();
        for (var start = 0; start < words.Count;)
        {
            List<ReadWord> group = [words[start]];
            group.AddRange(words.Skip(start + 1).TakeWhile(next => AreMissedTogether(words[start], next)));
            groups.Add(Of(group[0], string.Join(' ', group.Select(w => w.Text))));
            start += group.Count;
        }

        return groups;
    }

    /// <summary>Every text that the groups can make, the one of the main reader first, then those with the fewest changes.</summary>
    public static IEnumerable<string> All(IReadOnlyList<IReadOnlyList<string>> groups)
    {
        var count = groups.Aggregate(1L, (product, group) => Math.Min(product * group.Count, MaxReadings + 1));
        return (count > MaxReadings ? OneByOne(groups) : Together(groups)).Select(Join).Distinct();
    }

    /// <summary>
    /// The same groups once the calculation that the line copies is known: the worksheet tells what is before the equal sign
    /// better than a reader.
    /// </summary>
    public static IReadOnlyList<IReadOnlyList<string>> Settle(IReadOnlyList<IReadOnlyList<string>> groups)
    {
        var statement = groups.TakeWhile(group => !group.Any(text => text.Split(' ').Contains(Equal))).Count();
        return [.. groups.Select((group, i) => i < statement ? group.Take(1).ToList() : group)];
    }

    /// <summary>The same groups without what only the second reader saw.</summary>
    public static IReadOnlyList<IReadOnlyList<string>> WithoutExtras(IReadOnlyList<IReadOnlyList<string>> groups) => [.. groups.Where(group => group[0].Length > 0)];

    /// <summary>A number that a single reader saw may not be there. A sign alone is only small, and easily missed.</summary>
    private static IReadOnlyList<string> Of(ReadWord word, string text)
    {
        if (!word.IsDoubtful) return [text];
        if (word.IsExtra) return ["", text];
        if (word.Alternative is { } alternative) return IsOneTakenForSeven(text, alternative) ? [text] : [text, alternative];
        return text.Any(char.IsAsciiDigit) ? [text, ""] : [text];
    }

    /// <summary>The usual mistake of the second reader: a pupil seldom writes 73/6 where 13/6 makes sense.</summary>
    private static bool IsOneTakenForSeven(string main, string second) =>
        main.Length == second.Length && main.Zip(second).All(pair => pair.First == pair.Second || pair is ('1', '7'));

    /// <summary>Not across an equal sign: a result can be missed without its calculation.</summary>
    private static bool AreMissedTogether(ReadWord word, ReadWord next) =>
        IsMissed(word) && IsMissed(next) && word.IsExtra == next.IsExtra && (word.IsExtra || (word.Text != Equal && next.Text != Equal));

    private static bool IsMissed(ReadWord word) => word is { IsDoubtful: true, Alternative: null };

    private static IEnumerable<List<string>> OneByOne(IReadOnlyList<IReadOnlyList<string>> groups)
    {
        List<string> main = [.. groups.Select(group => group[0])];
        return groups.SelectMany((group, i) => group.Skip(1).Select(other => main.Select((text, j) => i == j ? other : text).ToList())).Prepend(main);
    }

    private static IEnumerable<List<string>> Together(IReadOnlyList<IReadOnlyList<string>> groups)
    {
        List<(List<string> Texts, int Changes)> readings = [([], 0)];
        foreach (var group in groups)
            readings = [.. readings.SelectMany(r => group.Select((text, i) => (new List<string>([.. r.Texts, text]), r.Changes + (i > 0 ? 1 : 0))))];
        return readings.OrderBy(r => r.Changes).Select(r => r.Texts);
    }

    private static string Join(IEnumerable<string> texts) => string.Join(' ', texts.Where(text => text.Length > 0));
}
