namespace TeacherCorrector.Api.Grading;

/// <summary>Finds the equality expected for a question read on a photo: "17/5 = 3 u + 2/5", or "6 x 7 = 42" for a blank to fill in.</summary>
public static class ExpectedEquality
{
    /// <param name="isDecomposed">Whether the exercise asks for units and a fraction, when the answer has to be computed.</param>
    public static (string Text, AnswerSource Source) Find(ExerciseLine question, bool isDecomposed)
    {
        // A blank after the first equal sign is the place of the answer itself.
        var first = question.Text.Split('=')[0].Trim();
        var isFilledIn = first.Contains(AnswerKey.Blank, StringComparison.Ordinal);
        var statement = isFilledIn ? question.Text : first;
        var equality = isFilledIn ? statement : $"{statement} = {AnswerKey.Blank}";

        var calculation = MathsExpression.Parse(statement);

        // The correction of the teacher first: it is there because the other one is wrong.
        var answers = new[] { question.Correction, question.IsMarkedWrong ? null : question.Answer }.Select(Result).OfType<string>()
            .Select(answer => Fill(equality, answer)).ToList();
        if (answers.Find(answer => !calculation.HasWords && IsTrue(answer)) is { } right) return (right, AnswerSource.Photo);
        if (answers.Find(answer => calculation.HasWords || !CanBeComputed(answer)) is { } unknown) return (unknown, AnswerSource.Unverified);
        if (isFilledIn || calculation.HasWords || AnswerForm.Write(calculation, isDecomposed) is not { } computed) return (equality, AnswerSource.Missing);
        return (Fill(equality, computed), Result(question.Answer) is not null ? AnswerSource.Replaced : AnswerSource.Computed);
    }

    /// <summary>The end of an answer, without its steps nor its explanation. Null when no number is written there.</summary>
    public static string? Result(string? answer)
    {
        var end = MathsChain.BeforeLink(answer ?? "").Split('=')[^1].Trim();
        return end.Any(char.IsAsciiDigit) ? end : null;
    }

    private static string Fill(string equality, string answer) => equality.Replace(AnswerKey.Blank, answer, StringComparison.Ordinal);

    private static bool CanBeComputed(string equality) => MathsChain.Split(equality)[0].Sides.All(side => side.Value is not null);

    /// <summary>Copying the calculation is no answer, however true it is.</summary>
    private static bool IsTrue(string equality)
    {
        var sides = MathsChain.Split(equality)[0].Sides;
        return CanBeComputed(equality) && sides.All(side => side.Value == sides[0].Value) && !sides[0].IsWrittenAs(sides[^1]);
    }
}
