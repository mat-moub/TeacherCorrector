namespace TeacherCorrector.Api.Reading;

/// <summary>
/// Cuts what a reader made up once caught in a loop. On an untidy page, Mistral OCR was seen to go on with a hundred lines
/// that stand nowhere: "99 x 1/5 = 99/5", "98 x 1/5 = 98/5"...
/// </summary>
public static class RunawayReading
{
    /// <summary>Fewer lines that look alike are an ordinary page.</summary>
    private const int MinRun = 10;

    /// <summary>A run is only made up when it holds this many times what the other reader saw of it: a times table is a run too.</summary>
    private const int MinExcess = 2;

    /// <summary>The second reading without the lines it made up. A run starts with the real ones: as many are kept as the main reader saw.</summary>
    public static IReadOnlyList<IReadOnlyList<SeenWord>> Cut(IReadOnlyList<MathsLine> main, IReadOnlyList<IReadOnlyList<SeenWord>> second)
    {
        var known = main.Select(line => ShapeOf(MathsText.Split(line.Text))).CountBy(shape => shape).ToDictionary();
        var kept = new List<IReadOnlyList<SeenWord>>();
        for (var start = 0; start < second.Count;)
        {
            var shape = ShapeOf(second[start].Select(word => word.Text));
            var run = second.Skip(start).TakeWhile(line => ShapeOf(line.Select(word => word.Text)) == shape).ToList();
            var real = known.GetValueOrDefault(shape);
            kept.AddRange(run.Count >= MinRun && run.Count > real * MinExcess ? run.Take(real) : run);
            start += run.Count;
        }

        return kept;
    }

    /// <summary>A line whose numbers are hidden: a loop only changes them. The words are left out, since the two readers do not see the same ones.</summary>
    private static string ShapeOf(IEnumerable<string> parts) =>
        string.Join(' ', parts.Where(part => MathsText.IsNumber(part) || MathsText.IsSign(part)).Select(part => !MathsText.IsNumber(part) ? part : part.Contains('/', StringComparison.Ordinal) ? "n/n" : "n"));
}
