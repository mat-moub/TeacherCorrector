using TeacherCorrector.Api.Reading;

namespace TeacherCorrector.Api.Grading;

/// <summary>A chain of equalities: "3 + 1/4 = 12/4 + 1/4 = 13/4".</summary>
/// <param name="Sides">What stands between the equal signs. Never empty, but a side can be.</param>
public sealed record MathsChain(IReadOnlyList<MathsExpression> Sides)
{
    private const string Equal = "=";

    /// <summary>The words that start another calculation, most often the check of the first one: "= 6 car 3 x 6 = 18".</summary>
    private static readonly HashSet<string> Links = new(StringComparer.OrdinalIgnoreCase) { "car", "donc", "parce" };

    /// <summary>What is written before a word that starts another calculation: "6 u" in "6 u car 3 x 6 = 18".</summary>
    public static string BeforeLink(string text) => string.Join(' ', text.Split(' ').TakeWhile(word => !Links.Contains(word)));

    /// <summary>Whether a sign joins a line to the one above it.</summary>
    public static bool GoesOn(string above, string line) => GoesOn(MathsText.Split(above), MathsText.Split(line));

    /// <summary>The chains of what a pupil wrote for a question. A line goes on with the one above when a sign joins them.</summary>
    public static IReadOnlyList<MathsChain> Split(string text)
    {
        List<List<string>> chains = [[]];
        foreach (var line in text.Split('\n').Select(MathsText.Split).Where(line => line.Count > 0))
        {
            if (chains[^1].Count > 0 && !GoesOn(chains[^1], line)) chains.Add([]);
            foreach (var part in line)
            {
                if (Links.Contains(part)) chains.Add([]);
                else chains[^1].Add(part);
            }
        }

        var written = chains.Select(Read).Where(c => c.Sides.Any(side => !side.IsEmpty)).ToList();
        return written.Count > 0 ? written : [new([new([])])];
    }

    private static bool GoesOn(IReadOnlyList<string> above, IReadOnlyList<string> line) => above.Count > 0 && line.Count > 0 && (IsOperation(line[0]) || IsOperation(above[^1]));

    private static bool IsOperation(string part) => part is Equal or "+" or "-" or "x" or ":";

    private static MathsChain Read(List<string> parts)
    {
        List<List<string>> sides = [[]];
        foreach (var part in parts)
        {
            if (part == Equal) sides.Add([]);
            else sides[^1].Add(part);
        }

        return new([.. sides.Select(side => new MathsExpression(side))]);
    }
}
