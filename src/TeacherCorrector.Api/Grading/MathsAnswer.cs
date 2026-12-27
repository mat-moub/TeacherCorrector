namespace TeacherCorrector.Api.Grading;

/// <summary>Compares what a pupil wrote for a question with the expected answer. It only decides when there is no doubt.</summary>
public static class MathsAnswer
{
    public static AnswerFinding Judge(string? written, ExpectedAnswer expected)
    {
        if (written is null) return AnswerFinding.NotFound;
        var chains = MathsChain.Split(written);
        var main = chains.FirstOrDefault(c => c.Sides[0].IsWrittenAs(expected.Statement));

        // A calculation of its own beside the question: the answer may be in either.
        var isAlone = chains.Count == 1;
        main ??= chains[0];
        var steps = main.Sides.Where(side => !side.IsEmpty).ToList();
        if (HasNoAnswer(main, steps, expected)) return isAlone ? AnswerFinding.NoAnswer : AnswerFinding.Unclear;

        var last = main.Sides[^1];
        if (last.IsWrittenAs(expected.Answer))
            return steps.TrueForAll(IsTrue) && chains.All(c => c == main || IsConsistent(c)) ? AnswerFinding.Expected : AnswerFinding.WrongStep;
        if (last.Value is null || expected.Value is null) return AnswerFinding.Unclear;
        if (last.Value == expected.Value) return AnswerFinding.OtherForm;
        return isAlone || main.Sides[0].IsWrittenAs(expected.Statement) ? AnswerFinding.OtherResult : AnswerFinding.Unclear;

        bool IsTrue(MathsExpression side) => side.IsWrittenAs(expected.Answer) || (side.Value is { } value && value == expected.Value);
    }

    /// <summary>Whether the pupil is right. Null when it takes the teacher to decide.</summary>
    public static bool? IsRight(AnswerFinding finding) => finding switch
    {
        AnswerFinding.Expected => true,
        AnswerFinding.OtherResult or AnswerFinding.NoAnswer or AnswerFinding.NotFound => false,
        _ => null
    };

    private static bool HasNoAnswer(MathsChain main, List<MathsExpression> steps, ExpectedAnswer expected) =>
        main.Sides[^1].IsEmpty || (steps.Count == 1 && steps[0].IsWrittenAs(expected.Statement));

    private static bool IsConsistent(MathsChain chain) => chain.Sides.All(side => side.Value is { } value && value == chain.Sides[0].Value);
}
