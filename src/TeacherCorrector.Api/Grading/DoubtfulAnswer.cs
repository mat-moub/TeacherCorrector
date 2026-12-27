using TeacherCorrector.Api.Reading;

namespace TeacherCorrector.Api.Grading;

/// <param name="IsRight">Null while it takes the teacher to decide.</param>
/// <param name="OtherReading">What the pupil may have written instead, when it would change the verdict. Empty when it is the same with a part that one reader did not see. Null without such a doubt.</param>
public sealed record AnswerVerdict(AnswerFinding Finding, bool? IsRight, string? OtherReading = null);

/// <summary>
/// Judges an answer in all the ways it can be read. A doubt is only worth the time of the teacher when it changes the
/// verdict: the others are never shown. What only the second reader saw is too often misread to make a right answer
/// doubtful, or to decide alone.
/// </summary>
public static class DoubtfulAnswer
{
    /// <param name="lines">What the main reader saw of the answer.</param>
    /// <param name="question">The question they answer.</param>
    /// <param name="judge">Judges one reading of the lines.</param>
    public static AnswerVerdict Judge(IReadOnlyList<CopyLine> lines, ExpectedAnswer question, Func<string?, AnswerFinding> judge)
    {
        var written = CopyLine.Write(lines);
        var finding = judge(written);
        var isRight = MathsAnswer.IsRight(finding);
        List<string> others = [.. CopyLine.WriteOthers(lines, question.Statement, withExtras: isRight != true).Where(text => IsOther(judge(text)))];

        // The one that settles the question tells more than another doubt.
        var other = others.Find(text => MathsAnswer.IsRight(judge(text)) is not null) ?? others.FirstOrDefault();
        if (other is null) return new(finding, isRight);
        return new(finding, null, IsPart(other) ? "" : other);

        // Without what a single reader saw, the answer is cut: shown to the teacher, it would mean nothing.
        bool IsPart(string text) => MathsText.Split(text).Count < MathsText.Split(written!).Count;

        // What cannot be computed is a misreading rather than what the pupil wrote.
        bool IsOther(AnswerFinding found) => found != AnswerFinding.Unclear && MathsAnswer.IsRight(found) != isRight;
    }

    /// <summary>Completes the verdict with the lines that only the second reader saw.</summary>
    public static AnswerVerdict Complete(AnswerVerdict verdict, IReadOnlyList<CopyLine> extras, Func<string?, AnswerFinding> judge)
    {
        if (extras.Count == 0) return verdict;
        var written = CopyLine.Write(extras);
        var finding = judge(written);
        if (verdict.Finding == AnswerFinding.NotFound) return new(finding, null, "");
        return verdict.IsRight == false && finding == AnswerFinding.Expected ? verdict with { IsRight = null, OtherReading = written } : verdict;
    }
}
