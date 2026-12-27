namespace TeacherCorrector.Api.Grading;

/// <summary>Finds the answer to each question of a worksheet in the lines of a copy, and judges it.</summary>
public static class MathsGrader
{
    /// <param name="lines">In the order of the copy.</param>
    /// <param name="key">The questions of the worksheet.</param>
    /// <param name="areStarsOptional">The questions marked with a star do not count in the score.</param>
    public static GradedMaths Grade(IReadOnlyList<CopyLine> lines, IReadOnlyList<ExpectedAnswer> key, bool areStarsOptional)
    {
        var found = AnswerSearch.Find(lines, key).ToLookup(a => a.Question);
        List<string> outside = [.. found[null].SelectMany(a => a.Lines).Select(l => l.Text)];
        var hasRest = outside.Exists(text => text.Any(char.IsAsciiDigit));
        List<JudgedAnswer> judged = [.. key.Select(q => Judge(q, [.. found[q]], areStarsOptional && q.IsStarred, hasRest))];
        PointOutMisplaced(judged);
        return new([.. judged.Select(j => j.Graded)], outside);
    }

    private static JudgedAnswer Judge(ExpectedAnswer question, List<FoundAnswer> found, bool isOptional, bool hasRest)
    {
        List<CopyLine> lines = [.. found.SelectMany(a => a.Lines)];
        var written = lines.Count == 0 ? null : string.Join('\n', lines.Select(l => l.Text));
        AnswerClue? clue = found.Count == 0 ? null : found.Min(a => a.Clue);
        var finding = MathsAnswer.Judge(written, question);

        // Written where the answer should be, but nothing says so: only the right answer leaves no doubt.
        if (clue == AnswerClue.Order && finding != AnswerFinding.Expected) finding = AnswerFinding.Unnumbered;

        // What is left on the copy may be the answer.
        var isRight = finding == AnswerFinding.NotFound && hasRest ? null : MathsAnswer.IsRight(finding);
        return new(question, clue, lines, new(question.Label, question.IsStarred, isOptional, question.Text, written, finding, isRight, CopyLine.Join(lines)));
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
