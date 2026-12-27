using TeacherCorrector.Api.Reading;

namespace TeacherCorrector.Api.Grading;

/// <summary>Finds, from the text already read, the pages that show each worksheet of an assignment. No photo is looked at.</summary>
public static class WorksheetCopies
{
    /// <summary>With half of its calculations in common with another one, a page shows the same worksheet: pupils skip questions, and readers miss some.</summary>
    private const double MinShareInCommon = 0.5;

    /// <summary>A single calculation says nothing of the page it is on.</summary>
    private const int MinCalculations = 2;

    /// <summary>One group for each worksheet, its best page first.</summary>
    /// <param name="pages">Each page with its lines, as they are kept in the database.</param>
    public static IReadOnlyList<IReadOnlyList<T>> Group<T>(IEnumerable<(T Page, string Lines)> pages)
    {
        var groups = new List<(IReadOnlySet<string> Calculations, List<T> Pages)>();
        foreach (var (page, lines) in pages.OrderByDescending(p => Printed(p.Lines)).ToList())
        {
            var calculations = Statements(WorksheetSearch.Calculations(lines));
            if (calculations.Count < MinCalculations) continue;
            var group = groups.Find(g => IsSame(g.Calculations, calculations));
            if (group.Pages is null) groups.Add((calculations, [page]));
            else group.Pages.Add(page);
        }

        return [.. groups.Select(g => g.Pages)];
    }

    /// <summary>Whether two texts hold the questions of the same worksheet.</summary>
    public static bool IsSame(string text, string other) => IsSame(Statements(AnswerKey.Parse(text).Select(q => q.Statement)), Statements(AnswerKey.Parse(other).Select(q => q.Statement)));

    private static bool IsSame(IReadOnlySet<string> some, IReadOnlySet<string> others) =>
        some.Overlaps(others) && some.Count(others.Contains) >= Math.Min(some.Count, others.Count) * MinShareInCommon;

    /// <summary>What was set aside is most often printed: a page with much of it has a blank worksheet, the best one to read.</summary>
    private static int Printed(string lines) => ReadingText.Parse(lines).Count(line => line is [{ } first, ..] && MathsText.IsNumber(first.Text) && line.All(w => w.IsSetAside));

    /// <summary>A number alone is a label or a result, and words make an instruction.</summary>
    private static HashSet<string> Statements(IEnumerable<MathsExpression> sides) =>
        [.. sides.Where(side => !side.HasWords && (side.Parts.Count > 1 || side.Parts[0].Contains('/', StringComparison.Ordinal))).Select(side => string.Join(' ', side.Parts))];
}
