using System.Text.RegularExpressions;
using TeacherCorrector.Api.Reading;

namespace TeacherCorrector.Api.Grading;

/// <summary>A question of a maths assignment, with its answer.</summary>
/// <param name="Label">The number of the exercise and the letter of the question, such as "2a".</param>
/// <param name="IsStarred">Marked with a star on the worksheet: the teacher tells whether it is optional.</param>
/// <param name="Text">The calculation and its answer, as the teacher typed them.</param>
public sealed record ExpectedAnswer(string Label, bool IsStarred, string Text)
{
    private readonly IReadOnlyList<MathsExpression> sides = MathsChain.Split(Text)[0].Sides;

    /// <summary>What the pupil had to compute.</summary>
    public MathsExpression Statement => sides[0];

    public MathsExpression Answer => sides[^1];

    /// <summary>What every step of the pupil must be worth. Null when neither the answer nor the statement can be computed.</summary>
    public Fraction? Value => Answer.Value ?? Statement.Value;

    /// <summary>The answer is not worth its own calculation: most often a slip of the teacher.</summary>
    public bool IsDoubtful => Answer.Value is { } answer && Statement.Value is { } statement && answer != statement;
}

/// <summary>Finds the questions in what the teacher typed: one per line, "2a) 18/3 = 6". The other lines are the wording of the exercises.</summary>
public static partial class AnswerKey
{
    /// <summary>Stands for an answer still to be written. Its line is no question yet.</summary>
    public const string Blank = "…";

    /// <summary>The line of a question, as <see cref="Parse"/> reads it.</summary>
    public static string Write(string label, bool isStarred, string text) => $"{label}{(isStarred ? "*" : "")}) {text}";

    /// <summary>Whether a label, once normalized, is one that <see cref="Parse"/> finds.</summary>
    public static bool IsLabel(string label) => Label().IsMatch(label);

    /// <summary>In the order of the text. A label used twice keeps its first question.</summary>
    public static IReadOnlyList<ExpectedAnswer> Parse(string text) =>
        [.. text.Split('\n').Where(line => !Unanswered().IsMatch(line)).Select(line => Question().Match(line)).Where(m => m.Success).Select(ToAnswer).Where(a => a.Answer is { IsEmpty: false } && a.Statement is { IsEmpty: false }).DistinctBy(a => a.Label)];

    private static ExpectedAnswer ToAnswer(Match line) =>
        new(MathsLabel.Normalize(line.Groups["label"].Value), line.Groups["star"].Captures.Count > 0, line.Groups["text"].Value.Trim());

    // A bare number needs a mark after it: "18 = 6 x 3" has no label. Nor is "6 x 7" the question 6x.
    [GeneratedRegex(@"^\s*(?<star>[*★☆])?\s*(?<label>(?:\d+\s*[.)]?\s*)?[a-wyz](?=[\s.):*★☆])|\d+(?=\s*[*★☆]?\s*[.):]\s))\s*(?<star>[*★☆])?\s*[.):]*\s*(?<star>[*★☆])?\s*(?<text>[\d(][^=]*=.+)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Question();

    [GeneratedRegex(@"^(?:\d+[a-wyz]?|[a-wyz])$", RegexOptions.CultureInvariant)]
    private static partial Regex Label();

    [GeneratedRegex(@"…|\.{3}|\?")]
    private static partial Regex Unanswered();
}
