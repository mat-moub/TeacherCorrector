namespace TeacherCorrector.Api.Reading;

/// <summary>
/// Compares two readings of a page of maths. The two readers follow the page in different orders when questions stand side
/// by side: each line of the main one is looked for anywhere in the other. Only numbers and signs raise doubts, because a
/// result does not depend on how a word is spelled.
/// </summary>
public static class MathsComparison
{
    /// <summary>Below two skipped parts: a number read otherwise is one doubt, with its other reading.</summary>
    private const double OtherReadingCost = 0.9;

    /// <summary>
    /// Added to the above at the start of a line, and less and less after it. A line starts with what was asked: between two
    /// parts of the page that look alike, the one that starts the same is the right one.
    /// </summary>
    private const double OtherStartCost = 0.05;

    /// <summary>With fewer of its numbers found, a line was not seen by the second reader: what was read there says nothing about it.</summary>
    private const double MinShareFound = 0.5;

    /// <summary>The main reading with its doubts, completed with the numbers that only the second reader saw.</summary>
    /// <param name="main">The lines of the main reader.</param>
    /// <param name="second">The parts seen by the second reader, as <see cref="MathsText"/> cuts them.</param>
    public static IReadOnlyList<IReadOnlyList<ReadWord>> Compare(IReadOnlyList<MathsLine> main, IReadOnlyList<IReadOnlyList<SeenWord>> second)
    {
        List<LineWord> seen = [.. RunawayReading.Cut(main, second).SelectMany((line, number) => line.Select(part => new LineWord(part, number)))];
        var owners = new ComparedLine?[seen.Count];
        List<ComparedLine> lines = [.. FindAll(main, seen, owners).Where(line => line.Parts.Count > 0)];
        AddMissed(lines, seen, owners);
        return [.. lines.Select((line, i) => ToWords(line, i > 0 ? lines[i - 1].Line?.Label : null)).Where(words => words.Count > 0)];
    }

    /// <summary>
    /// Finds each line in the second reading, the surest ones first. What answers one line answers no other: a question
    /// whose numbers were misread would otherwise be compared with its neighbour.
    /// </summary>
    /// <param name="main">The lines of the main reader.</param>
    /// <param name="seen">The second reading.</param>
    /// <param name="owners">Receives the line that each part of the second reading answers.</param>
    private static ComparedLine[] FindAll(IReadOnlyList<MathsLine> main, List<LineWord> seen, ComparedLine?[] owners)
    {
        var lines = new ComparedLine[main.Count];
        foreach (var i in Enumerable.Range(0, main.Count).OrderBy(i => ShareOfDoubts(Find(main[i], seen, new ComparedLine?[seen.Count]))).ToList())
        {
            lines[i] = Find(main[i], seen, owners);
            foreach (var position in lines[i].Parts.Select(p => p.Position).OfType<int>()) owners[position] = lines[i];
        }

        return lines;
    }

    private static double ShareOfDoubts(ComparedLine line) => line.Parts.Count == 0 ? 1 : line.Parts.Average(p => Judge(p) is { IsDoubtful: true } ? 1 : 0);

    /// <summary>Pairs a line with the part of the second reading that is the closest to it, among those that answer no line yet.</summary>
    private static ComparedLine Find(MathsLine line, List<LineWord> seen, ComparedLine?[] owners)
    {
        var parts = MathsText.Split(line.Text);
        var pairs = SequenceAlignment.Find(parts.Count, seen.Count,
            (m, s) => owners[s] is null ? PairCost(parts[m], seen[s].Seen.Text, (double)m / parts.Count) : double.PositiveInfinity);
        pairs.RemoveAll(p => p is { Main: null, Second: { } s } && owners[s] is not null);
        var numbers = parts.Count(MathsText.IsNumber);
        var found = pairs.Count(p => p is { Main: { } m, Second: { } s } && MathsText.IsNumber(parts[m]) && MathsText.IsSame(parts[m], seen[s].Seen.Text));
        if (found < numbers * MinShareFound) pairs = [.. parts.Select((_, m) => ((int?)m, (int?)null))];
        return new(line, [.. pairs.Select(p => new ComparedPart(p.Main is { } m ? parts[m] : null, p.Second is { } s ? seen[s].Seen : null, p.Second))]);
    }

    private static double PairCost(string main, string second, double shareBefore)
    {
        if (MathsText.IsSame(main, second)) return 0;
        var isSameKind = MathsText.IsNumber(main) == MathsText.IsNumber(second) && MathsText.IsSign(main) == MathsText.IsSign(second);
        return isSameKind ? OtherReadingCost + (OtherStartCost * (1 - shareBefore)) : double.PositiveInfinity;
    }

    /// <summary>
    /// Adds the numbers that no line of the main reader answers: at the end of the line they follow, or on a line of their
    /// own for a whole calculation. Other numbers alone, such as a score, are left out.
    /// </summary>
    private static void AddMissed(List<ComparedLine> lines, List<LineWord> seen, ComparedLine?[] owners)
    {
        for (var start = 0; start < seen.Count; start++)
        {
            if (owners[start] is not null) continue;
            var end = start;
            while (end < seen.Count && owners[end] is null && seen[end].Line == seen[start].Line) end++;
            AddRun(start, end);
            start = end - 1;
        }

        void AddRun(int start, int end)
        {
            List<ComparedPart> missed = [.. Enumerable.Range(start, end - start).Select(s => new ComparedPart(null, seen[s].Seen, s))];
            if (!missed.Exists(p => MathsText.IsNumber(p.Second!.Text))) return;
            var before = start > 0 && seen[start - 1].Line == seen[start].Line ? owners[start - 1] : null;
            var after = end < seen.Count && seen[end].Line == seen[start].Line ? owners[end] : null;
            if (before is not null) before.Parts.AddRange(missed);
            else if (after is not null) after.Parts.InsertRange(0, missed);
            else if (missed.Exists(p => p.Second!.Text == "=")) InsertAfterPrevious(new(null, missed), start);
        }

        // Where the second reader saw it: after the line that owns the nearest part before it.
        void InsertAfterPrevious(ComparedLine line, int start)
        {
            var previous = owners.Take(start).LastOrDefault(owner => owner is not null);
            lines.Insert(previous is null ? 0 : lines.IndexOf(previous) + 1, line);
        }
    }

    /// <param name="line">The compared line.</param>
    /// <param name="formerLabel">The label of the line above. An answer that goes on below its question shows its label once.</param>
    private static List<ReadWord> ToWords(ComparedLine line, string? formerLabel)
    {
        var isSetAside = line.Line is { IsQuestion: false };
        var words = line.Parts.Select(Judge).OfType<ReadWord>().Select(w => isSetAside ? w with { IsSetAside = true } : w).ToList();
        if (words.Count > 0 && line.Line is { IsQuestion: true, Label: { Length: > 0 } label } && label != formerLabel) words.Insert(0, new(MathsLabel.Format(label), null, false));
        return [.. words.Select(w => w with { Zone = line.Line?.Zone })];
    }

    /// <summary>Null for a word that only the second reader saw: often a mark of the teacher, and never a part of the result.</summary>
    private static ReadWord? Judge(ComparedPart part)
    {
        var (main, second, place) = (part.Main, part.Second?.Text, part.Second?.Place);
        if (main is null) return IsWord(second!) ? null : new(second!, null, true, Place: place, IsExtra: true);
        var isSure = IsWord(main) || (second is not null && MathsText.IsSame(main, second));
        return new(main, isSure ? null : second, !isSure, Place: place);
    }

    private static bool IsWord(string part) => !MathsText.IsNumber(part) && !MathsText.IsSign(part);

    /// <summary>A part of a line as each reader saw it, null for the one that missed it.</summary>
    /// <param name="Main">What the main reader read, which does not tell where.</param>
    /// <param name="Second">What the second reader saw. Its place is that of the part.</param>
    /// <param name="Position">Where the second reader saw it, counted through the page.</param>
    private sealed record ComparedPart(string? Main, SeenWord? Second, int? Position);

    /// <param name="Line">Null for a line that only the second reader saw.</param>
    private sealed record ComparedLine(MathsLine? Line, List<ComparedPart> Parts);
}
