namespace TeacherCorrector.Api.Reading;

/// <summary>Where a line of maths is, with what was seen on it.</summary>
public sealed record PlacedLine(WordPlace Place, IReadOnlyList<SeenMark> Marks);

/// <summary>
/// Finds the lines of a block on the photo. A block of one line is the place of that line. The lines of a longer one are
/// followed from top to bottom on the words that another reader placed. They share the height of the block about equally,
/// except when it is the whole page: only their order is then known.
/// </summary>
public static class MathsLinePlaces
{
    /// <summary>A line of fractions is seen as several rows: the top numbers, the signs, the bottom ones.</summary>
    private const int MaxRows = 4;

    /// <summary>What it costs to take a digit or a sign for another one: any line of maths has some to give.</summary>
    private const double MisreadCost = 1;

    /// <summary>How far from the middle of its share of the block a line may stand, in heights of a line, before it costs anything.</summary>
    private const double FreeDistance = 0.25;

    /// <summary>On a whole page, with more of a line missing or different, what was seen there is another line. No place is better than a wrong one.</summary>
    private const double MaxShareOfDifference = 0.5;

    /// <summary>The place of each line of a block, null for one that was not found on a whole page.</summary>
    /// <param name="lines">The lines, without the empty ones.</param>
    /// <param name="block">Where the whole block is.</param>
    /// <param name="rows">The words of the page that the other reader placed, row by row from top to bottom.</param>
    public static IReadOnlyList<PlacedLine?> Find(IReadOnlyList<string> lines, WordPlace block, IReadOnlyList<IReadOnlyList<SeenWord>> rows)
    {
        List<List<SeenMark>> marks = [.. rows.Select(row => SeenMark.On(block, row)).Where(row => row.Count > 0)];
        var isWholePage = block == WordPlace.WholePhoto;
        if (lines.Count == 1 && !isWholePage) return [new(block, Join(marks))];
        List<WordPlace?> shares = [.. lines.Select((_, line) => isWholePage ? null : Share(block, line, lines.Count))];
        List<List<char>> characters = [.. lines.Select(SeenMark.Characters)];
        var runs = RunAlignment.Find(
            [.. lines.Select(_ => MaxRows)],
            [.. marks.Select(row => row.Count * SeenMark.SkippedCost)],
            (line, run) => Cost(characters[line], shares[line], [.. Take(run).SelectMany(row => row)]));
        return [.. runs.Select((run, line) => Place(shares[line], Join(Take(run))))];

        List<List<SeenMark>> Take(Run run) => marks.GetRange(run.Start, run.Count);
    }

    private static WordPlace Share(WordPlace block, int line, int lines)
    {
        var height = block.Height / lines;
        return WordPlace.Around([(block.Left, block.Top + (line * height)), (block.Left + block.Width, block.Top + ((line + 1) * height))]);
    }

    /// <summary>
    /// In a block, the height of the marks tells whose they are, even when most of the line was not seen. On a whole page, those
    /// that are not of the line are refused at any cost: it would otherwise take them for the few it has in common with them.
    /// </summary>
    private static double Cost(List<char> line, WordPlace? share, List<SeenMark> marks)
    {
        var difference = SeenMark.Difference(line, marks, MisreadCost);
        if (share is not null) return difference + marks.Sum(mark => DistanceFrom(share, mark.Place));
        return marks.Count > 0 && difference > line.Count * MaxShareOfDifference ? double.PositiveInfinity : difference;
    }

    private static double DistanceFrom(WordPlace share, WordPlace mark) => Math.Max(0, (Math.Abs(MiddleOf(mark) - MiddleOf(share)) / share.Height) - FreeDistance);

    private static double MiddleOf(WordPlace place) => place.Top + (place.Height / 2);

    /// <summary>In a block, the line starts where the block does: its first number may not have been seen.</summary>
    private static PlacedLine? Place(WordPlace? share, List<SeenMark> marks)
    {
        if (marks.Count == 0) return share is null ? null : new(share, marks);
        var seen = SeenMark.Around(marks);
        return new(share is null ? seen : seen.Union(seen with { Left = share.Left }), marks);
    }

    /// <summary>From left to right: the two numbers of a fraction come together, in any order.</summary>
    private static List<SeenMark> Join(IEnumerable<List<SeenMark>> rows) => [.. rows.SelectMany(row => row).OrderBy(mark => mark.Middle)];
}
