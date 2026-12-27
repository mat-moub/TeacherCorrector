namespace TeacherCorrector.Api.Grading;

/// <summary>Finds the answer to each question of a worksheet in the lines of a copy, and judges it.</summary>
public static class MathsGrader
{
    /// <param name="lines">In the order of the copy.</param>
    /// <param name="key">The questions of the worksheet.</param>
    /// <param name="areStarsOptional">The questions marked with a star do not count in the score.</param>
    public static GradedMaths Grade(IReadOnlyList<CopyLine> lines, IReadOnlyList<ExpectedAnswer> key, bool areStarsOptional)
    {
        var found = AnswerSearch.Find([.. lines.Where(l => !l.IsExtra)], key).ToLookup(a => a.Question);
        var completed = AnswerSearch.Find(lines, key).ToLookup(a => a.Question);
        List<JudgedAnswer> judged = [.. key.Select(q => Judge(q, [.. found[q]], [.. completed[q]], areStarsOptional && q.IsStarred))];
        List<string> outside = [.. lines.Where(line => !judged.Exists(j => j.Lines.Contains(line))).Select(line => line.Text)];
        if (outside.Exists(text => text.Any(char.IsAsciiDigit))) DoubtNotFound(judged);
        PointOutMisplaced(judged);
        return new([.. judged.Select(j => j.Graded)], outside);
    }

    /// <param name="question">The question to judge.</param>
    /// <param name="found">What the main reader saw of the answer.</param>
    /// <param name="completed">The same with what only the second reader saw.</param>
    /// <param name="isOptional">It does not count in the score.</param>
    private static JudgedAnswer Judge(ExpectedAnswer question, List<FoundAnswer> found, List<FoundAnswer> completed, bool isOptional)
    {
        List<CopyLine> lines = [.. found.SelectMany(a => a.Lines)], extras = [.. completed.SelectMany(a => a.Lines).Where(l => l.IsExtra)];
        var known = lines.Count > 0 ? found : completed;
        AnswerClue? clue = known.Count == 0 ? null : known.Min(a => a.Clue);
        var verdict = DoubtfulAnswer.Complete(DoubtfulAnswer.Judge(lines, question, Find), extras, Find);
        if (lines.Count == 0) lines = extras;
        return new(question, clue, lines,
            new(question.Label, question.IsStarred, isOptional, question.Text, CopyLine.Write(lines), verdict.Finding, verdict.IsRight, CopyLine.Join(lines), OtherReading: verdict.OtherReading));

        // Written where the answer should be, but nothing says so: only the right answer leaves no doubt.
        AnswerFinding Find(string? written) =>
            MathsAnswer.Judge(written, question) is var finding && clue == AnswerClue.Order && finding != AnswerFinding.Expected ? AnswerFinding.Unnumbered : finding;
    }

    /// <summary>What is left on the copy may be the answer.</summary>
    private static void DoubtNotFound(List<JudgedAnswer> judged)
    {
        for (var i = 0; i < judged.Count; i++)
            if (judged[i].Graded.Finding == AnswerFinding.NotFound) judged[i] = judged[i] with { Graded = judged[i].Graded with { IsRight = null } };
    }

    /// <summary>
    /// A wrong answer that is the one expected elsewhere may only be written, or read, beside the wrong label. The teacher
    /// then decides for both questions. A pupil who copied the calculation did answer it.
    /// </summary>
    private static void PointOutMisplaced(List<JudgedAnswer> judged)
    {
        List<(int Answer, int Expected)> misplaced = [];
        for (var i = 0; i < judged.Count; i++)
        {
            if (!judged[i].IsWrongByItsLabel) continue;
            var result = judged[i].Lines[^1].Result;
            List<int> expected = [.. Enumerable.Range(0, judged.Count).Where(j => j != i && judged[j].MayBeElsewhere && judged[j].Question.Answer.IsWrittenAs(result))];
            if (expected.Count == 1) misplaced.Add((i, expected[0]));
        }

        foreach (var (answer, expected) in misplaced)
        {
            Doubt(expected, judged[expected].Graded with { WrittenBeside = judged[answer].Question.Label });
            Doubt(answer, judged[answer].Graded with { Finding = AnswerFinding.Misplaced, ExpectedBeside = judged[expected].Question.Label });
        }

        void Doubt(int position, GradedQuestion graded) => judged[position] = judged[position] with { Graded = graded with { IsRight = null } };
    }

    /// <param name="Clue">Null when nothing was found.</param>
    private sealed record JudgedAnswer(ExpectedAnswer Question, AnswerClue? Clue, List<CopyLine> Lines, GradedQuestion Graded)
    {
        public bool IsWrongByItsLabel => Clue == AnswerClue.Label && Graded.Finding == AnswerFinding.OtherResult;

        public bool MayBeElsewhere => IsWrongByItsLabel || Graded.Finding is AnswerFinding.NotFound or AnswerFinding.NoAnswer;
    }
}
