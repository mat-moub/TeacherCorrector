namespace TeacherCorrector.Api.Reading;

/// <summary>Where a line of maths is, with what was seen on it.</summary>
public sealed record PlacedLine(WordPlace Place, IReadOnlyList<SeenMark> Marks);

/// <summary>
/// Finds the lines of a block on the photo. A block of one line is the place of that line. Of a longer one, such as a whole
/// page, only the order of the lines is known: they are followed from top to bottom on the words that another reader placed.
/// </summary>
public static class MathsLinePlaces
{
    /// <summary>A line of fractions is seen as several rows: the top numbers, the signs, the bottom ones.</summary>
    private const int MaxRows = 4;

    /// <summary>What it costs to take a digit or a sign for another one: any line of maths has some to give.</summary>
    private const double MisreadCost = 1;

    /// <summary>With more of a line missing or different, what was seen there is another line. No place is better than a wrong one.</summary>
    private const double MaxShareOfDifference = 0.5;

    /// <summary>The place of each line of a block, null for one that was not found.</summary>
    /// <param name="lines">The lines, without the empty ones.</param>
    /// <param name="block">Where the whole block is.</param>
    /// <param name="rows">The words of the page that the other reader placed, row by row from top to bottom.</param>
    public static IReadOnlyList<PlacedLine?> Find(IReadOnlyList<string> lines, WordPlace block, IReadOnlyList<IReadOnlyList<SeenWord>> rows)
    {
        List<List<SeenMark>> marks = [.. rows.Select(row => SeenMark.On(block, row)).Where(row => row.Count > 0)];
        if (lines.Count == 1 && block != WordPlace.WholePhoto) return [new(block, Join(marks))];
        List<List<char>> characters = [.. lines.Select(SeenMark.Characters)];
        var runs = RunAlignment.Find(
            [.. lines.Select(_ => MaxRows)],
            [.. marks.Select(row => row.Count * SeenMark.SkippedCost)],
            (line, run) => Cost(characters[line], marks.GetRange(run.Start, run.Count).SelectMany(row => row)));
        return [.. runs.Select(run => run.Count == 0 ? null : Place(Join(marks.GetRange(run.Start, run.Count))))];
    }

    /// <summary>Marks that are not those of the line are refused at any cost: it would otherwise take them for the few it has in common with them.</summary>
    private static double Cost(List<char> line, IEnumerable<SeenMark> marks)
    {
        List<SeenMark> seen = [.. marks];
        var difference = SeenMark.Difference(line, seen, MisreadCost);
        return seen.Count > 0 && difference > line.Count * MaxShareOfDifference ? double.PositiveInfinity : difference;
    }

    private static PlacedLine Place(List<SeenMark> marks) => new(SeenMark.Around(marks), marks);

    /// <summary>From left to right: the two numbers of a fraction come together, in any order.</summary>
    private static List<SeenMark> Join(IEnumerable<List<SeenMark>> rows) => [.. rows.SelectMany(row => row).OrderBy(mark => mark.Middle)];
}
