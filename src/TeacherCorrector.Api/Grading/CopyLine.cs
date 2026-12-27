using TeacherCorrector.Api.Reading;

namespace TeacherCorrector.Api.Grading;

/// <summary>A line that the pupil wrote.</summary>
/// <param name="Label">The label before it, normalized. Null when it has none.</param>
/// <param name="Text">Without its label.</param>
/// <param name="Spot">Where it is on the photos.</param>
public sealed record CopyLine(string? Label, string Text, WordSpot Spot)
{
    private readonly IReadOnlyList<MathsChain> chains = MathsChain.Split(Text);

    /// <summary>What the line starts with: the calculation, when the pupil copied it.</summary>
    public MathsExpression Statement => chains[0].Sides[0];

    /// <summary>What the line ends with.</summary>
    public MathsExpression Result => chains[^1].Sides[^1];

    /// <summary>A result written without its calculation: "6 u", or "3 u + 2/5".</summary>
    public bool IsLoneResult => chains is [{ Sides: [{ IsEmpty: false } side] }] && (AnswerForm.IsDecomposed(side) || !side.Parts.Any(MathsText.IsSign));

    /// <summary>Whether something is written after an equal sign.</summary>
    public bool HasEquality => chains.Any(chain => chain.Sides.Skip(1).Any(side => !side.IsEmpty));

    /// <summary>The lines of a copy, without the words set aside.</summary>
    /// <param name="pages">The number of each page and its lines, in the order of the copy.</param>
    public static IReadOnlyList<CopyLine> Read(IEnumerable<(int PageId, string Lines)> pages) =>
        [.. pages.SelectMany(p => ReadingText.Parse(p.Lines).Select(line => Read(p.PageId, line))).OfType<CopyLine>()];

    /// <summary>The place of some lines, on the page where they start.</summary>
    public static WordSpot? Join(IReadOnlyList<CopyLine> lines) =>
        lines.Count == 0 ? null : Join(lines[0].Spot.PageId, lines.Where(l => l.Spot.PageId == lines[0].Spot.PageId).Select(l => l.Spot.Place));

    /// <summary>Whether a step of the line, or its result, is worth something.</summary>
    public bool IsWorth(Fraction? value) => value is not null && chains.Any(chain => chain.Sides.Any(side => side.Value == value));

    private static CopyLine? Read(int pageId, IReadOnlyList<ReadWord> words)
    {
        var kept = words.Where(w => !w.IsSetAside).ToList();
        if (kept.Count == 0) return null;
        var (label, text) = MathsLabel.Take(string.Join(' ', kept.Select(w => w.Text)));
        return new(label, text, Join(pageId, kept.Select(w => w.Place)));
    }

    private static WordSpot Join(int pageId, IEnumerable<WordPlace?> places)
    {
        var known = places.OfType<WordPlace>().ToList();
        return new(pageId, known.Count == 0 ? null : known.Aggregate((all, place) => all.Union(place)));
    }
}
