namespace TeacherCorrector.Api.Grading;

/// <summary>Compares what a pupil wrote for a question with the expected answer. It only decides when there is no doubt.</summary>
public static class MathsAnswer
{
    public static AnswerFinding Judge(string? written, ExpectedAnswer expected)
    {
        if (written is null) return AnswerFinding.NotFound;
        var chains = MathsChain.Split(written);
        var main = chains.FirstOrDefault(c => c.Sides[0].IsWrittenAs(expected.Statement));

        // "1 = 6/6", then "6/6 + 3/6 = 9/6": the steps first, each on its line, and the answer at the end of the last one.
        if (main is null || HasNoAnswer(main, expected)) main = chains.LastOrDefault(c => !HasNoAnswer(c, expected) && Steps(c).TrueForAll(IsTrue)) ?? main;

        // A calculation of its own beside the question: the answer may be in either.
        var isAlone = chains.Count == 1;
        main ??= chains[0];
        if (HasNoAnswer(main, expected)) return isAlone ? AnswerFinding.NoAnswer : AnswerFinding.Unclear;

        var last = main.Sides[^1];
        if (last.IsWrittenAs(expected.Answer))
            return Steps(main).TrueForAll(IsTrue) && chains.All(c => c == main || IsConsistent(c)) ? AnswerFinding.Expected : AnswerFinding.WrongStep;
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

    private static bool HasNoAnswer(MathsChain chain, ExpectedAnswer expected) =>
        chain.Sides[^1].IsEmpty || (Steps(chain) is [var only] && only.IsWrittenAs(expected.Statement));

    private static List<MathsExpression> Steps(MathsChain chain) => [.. chain.Sides.Where(side => !side.IsEmpty)];

    private static bool IsConsistent(MathsChain chain) => chain.Sides.All(side => side.Value is { } value && value == chain.Sides[0].Value);
}
