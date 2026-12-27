namespace TeacherCorrector.Api.Grading;

/// <summary>What tells which question some lines answer, the surest first.</summary>
public enum AnswerClue
{
    /// <summary>The pupil copied the calculation of the question.</summary>
    Calculation,

    /// <summary>The label of the question is written before the answer.</summary>
    Label,

    /// <summary>Nothing but the order: the lines come where the answer should be.</summary>
    Order
}

/// <param name="Question">Null when the lines answer no question.</param>
/// <param name="Lines">In the order of the copy.</param>
public sealed record FoundAnswer(ExpectedAnswer? Question, AnswerClue Clue, List<CopyLine> Lines)
{
    /// <summary>Whether something is written there besides the copied calculation.</summary>
    public bool HasResult => Lines.Exists(line => line.HasEquality || (line.IsLoneResult && !line.Result.IsWrittenAs(Question!.Statement)));
}

/// <summary>Gives each line of a copy to the question it answers, whether or not the pupil wrote the labels.</summary>
public sealed class AnswerSearch
{
    private readonly IReadOnlyList<ExpectedAnswer> key;
    private readonly List<FoundAnswer> answers = [];

    /// <summary>The questions that a line names by its calculation or by its label: nothing else is given to them.</summary>
    private readonly HashSet<ExpectedAnswer> named;

    private AnswerSearch(IReadOnlyList<CopyLine> lines, IReadOnlyList<ExpectedAnswer> key)
    {
        this.key = key;
        var clues = lines.Select(FindNamed).ToList();
        named = [.. clues.Select(c => c.Question).OfType<ExpectedAnswer>()];
        foreach (var (line, (question, clue)) in lines.Zip(clues)) Add(line, question, clue);
    }

    /// <summary>In the order of the copy. A question can come several times.</summary>
    public static IReadOnlyList<FoundAnswer> Find(IReadOnlyList<CopyLine> lines, IReadOnlyList<ExpectedAnswer> key) => new AnswerSearch(lines, key).answers;

    /// <summary>A line without a label goes on with the answer above it, unless it copies another question or is the next answer.</summary>
    private void Add(CopyLine line, ExpectedAnswer? question, AnswerClue clue)
    {
        var last = answers.LastOrDefault();
        if (line.Label is not null || (question is not null && question != last?.Question)) answers.Add(new(question, clue, [line]));
        else if (last is not null && (question is not null || IsPartOf(line, last))) last.Lines.Add(line);
        else answers.Add(new(IsAnswerTo(line, NextUnnamed()) ? NextUnnamed() : null, AnswerClue.Order, [line]));
    }

    /// <summary>
    /// By the calculation the pupil copied, which is surer than a label the reader may have guessed, then by the label, then
    /// by its letter alone when a single question has it.
    /// </summary>
    private (ExpectedAnswer? Question, AnswerClue Clue) FindNamed(CopyLine line)
    {
        var sameLabel = key.FirstOrDefault(q => q.Label == line.Label);
        var sameStatement = key.Where(q => q.Statement.IsWrittenAs(line.Statement)).ToList();
        if (sameStatement.Count > 0) return (sameLabel is not null && sameStatement.Contains(sameLabel) ? sameLabel : sameStatement[0], AnswerClue.Calculation);
        if (sameLabel is not null || line.Label is not { Length: 1 } letter) return (sameLabel, AnswerClue.Label);
        var sameLetter = key.Where(q => q.Label.EndsWith(letter, StringComparison.Ordinal)).ToList();
        return (sameLetter.Count == 1 ? sameLetter[0] : null, AnswerClue.Label);
    }

    private bool IsPartOf(CopyLine line, FoundAnswer above)
    {
        if (MathsChain.GoesOn(above.Lines[^1].Text, line.Text)) return true;
        var next = NextUnnamed();
        if (above.Question is not { } question) return !IsAnswerTo(line, next);
        if (!above.HasResult) return true;

        // The same result again is the answer to the next question only when it is the one expected there.
        if (line.IsLoneResult) return line.IsWorth(question.Value) && next?.Answer.IsWrittenAs(line.Result) != true;
        return line.IsWorth(question.Value) || !IsAnswerTo(line, next);
    }

    /// <summary>A result alone can be right or wrong. A calculation is known by what it is worth: it may be the check of another answer.</summary>
    private static bool IsAnswerTo(CopyLine line, ExpectedAnswer? question) => question is not null && (line.IsLoneResult || line.IsWorth(question.Value));

    /// <summary>The question that comes after the last one found. Null when its answer is elsewhere.</summary>
    private ExpectedAnswer? NextUnnamed()
    {
        var last = answers.FindLast(a => a.Question is not null)?.Question;
        var next = key.SkipWhile(q => last is not null && q != last).Skip(last is null ? 0 : 1).FirstOrDefault();
        return next is null || named.Contains(next) ? null : next;
    }
}
