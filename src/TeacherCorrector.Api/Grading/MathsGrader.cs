using TeacherCorrector.Api.Reading;

namespace TeacherCorrector.Api.Grading;

/// <summary>Finds the answer to each question of an assignment in the lines of a copy, and judges it.</summary>
public static class MathsGrader
{
    /// <param name="pages">The number of each page and its lines, in the order of the copy.</param>
    /// <param name="key">The questions of the assignment.</param>
    /// <param name="areStarsOptional">The questions marked with a star do not count in the score.</param>
    public static GradedMaths Grade(IEnumerable<(int PageId, string Lines)> pages, IReadOnlyList<ExpectedAnswer> key, bool areStarsOptional)
    {
        var answers = Gather(pages.SelectMany(p => ReadingText.Parse(p.Lines).Select(line => ToLine(p.PageId, line))).OfType<WrittenLine>(), key);
        var found = answers.ToLookup(a => a.Question, a => a.Lines);
        return new([.. key.Select(q => Judge(q, [.. found[q].SelectMany(lines => lines)], areStarsOptional && q.IsStarred))],
            [.. found[null].SelectMany(lines => lines).Select(l => l.Text)]);
    }

    private static GradedQuestion Judge(ExpectedAnswer question, List<WrittenLine> lines, bool isOptional)
    {
        var written = lines.Count == 0 ? null : string.Join('\n', lines.Select(l => l.Text));
        var finding = MathsAnswer.Judge(written, question);
        return new(question.Label, question.IsStarred, isOptional, question.Text, written, finding, MathsAnswer.IsRight(finding), Join(lines));
    }

    private static WrittenLine? ToLine(int pageId, IReadOnlyList<ReadWord> words)
    {
        var kept = words.Where(w => !w.IsSetAside).ToList();
        if (kept.Count == 0) return null;
        var (label, text) = MathsLabel.Take(string.Join(' ', kept.Select(w => w.Text)));
        return new(label, text, Join(pageId, kept.Select(w => w.Place)));
    }

    /// <summary>A line without a label goes on with the answer above it, unless it copies another question.</summary>
    private static List<(ExpectedAnswer? Question, List<WrittenLine> Lines)> Gather(IEnumerable<WrittenLine> lines, IReadOnlyList<ExpectedAnswer> key)
    {
        var answers = new List<(ExpectedAnswer? Question, List<WrittenLine> Lines)>();
        foreach (var line in lines)
        {
            var question = FindQuestion(line, key);
            if (answers.Count == 0 || line.Label is not null || (question is not null && question != answers[^1].Question)) answers.Add((question, []));
            answers[^1].Lines.Add(line);
        }

        return answers;
    }

    /// <summary>
    /// By the calculation the pupil copied, which is surer than a label the reader may have guessed, then by the label, then
    /// by its letter alone when a single question has it.
    /// </summary>
    private static ExpectedAnswer? FindQuestion(WrittenLine line, IReadOnlyList<ExpectedAnswer> key)
    {
        var sameLabel = key.FirstOrDefault(q => q.Label == line.Label);
        var statement = MathsChain.Split(line.Text)[0].Sides[0];
        var sameStatement = key.Where(q => q.Statement.IsWrittenAs(statement)).ToList();
        if (sameStatement.Count > 0) return sameLabel is not null && sameStatement.Contains(sameLabel) ? sameLabel : sameStatement[0];
        if (sameLabel is not null || line.Label is not { Length: 1 } letter) return sameLabel;
        var sameLetter = key.Where(q => q.Label.EndsWith(letter, StringComparison.Ordinal)).ToList();
        return sameLetter.Count == 1 ? sameLetter[0] : null;
    }

    /// <summary>The place of an answer on the page where it starts.</summary>
    private static WordSpot? Join(List<WrittenLine> lines) =>
        lines.Count == 0 ? null : Join(lines[0].Spot.PageId, lines.Where(l => l.Spot.PageId == lines[0].Spot.PageId).Select(l => l.Spot.Place));

    private static WordSpot Join(int pageId, IEnumerable<WordPlace?> places)
    {
        var known = places.OfType<WordPlace>().ToList();
        return new(pageId, known.Count == 0 ? null : known.Aggregate((all, place) => all.Union(place)));
    }

    private sealed record WrittenLine(string? Label, string Text, WordSpot Spot);
}
