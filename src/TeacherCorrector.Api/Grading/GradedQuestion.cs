using System.Text.Json;

namespace TeacherCorrector.Api.Grading;

/// <summary>What the comparison of an answer with the expected one found.</summary>
public enum AnswerFinding
{
    /// <summary>The expected answer, and every step is right.</summary>
    Expected,

    /// <summary>Another result.</summary>
    OtherResult,

    /// <summary>The question was copied without an answer.</summary>
    NoAnswer,

    /// <summary>Nothing on the copy answers the question.</summary>
    NotFound,

    /// <summary>Worth the expected answer, but written otherwise: 3 + 1/4 for 13/4.</summary>
    OtherForm,

    /// <summary>The expected answer, but a step before it or a check after it is wrong.</summary>
    WrongStep,

    /// <summary>What is written cannot be computed.</summary>
    Unclear,

    /// <summary>Written where the answer should be, without a label nor its calculation, and it is not the expected one.</summary>
    Unnumbered,

    /// <summary>The answer expected for another question.</summary>
    Misplaced
}

/// <summary>A question of the assignment next to what the pupil wrote.</summary>
/// <param name="Written">The lines of the copy that answer it. Null when there is none.</param>
/// <param name="IsRight">Null while it takes the teacher to decide.</param>
/// <param name="Spot">Null when nothing was written.</param>
/// <param name="WrittenBeside">The question whose place holds the answer to this one.</param>
/// <param name="ExpectedBeside">The question that this answer is expected for.</param>
/// <param name="OtherReading">What the pupil may have written instead, when it would change the verdict. Empty when one reader did not see all of the answer. Null without such a doubt.</param>
public sealed record GradedQuestion(string Label, bool IsStarred, bool IsOptional, string Expected, string? Written, AnswerFinding Finding, bool? IsRight, WordSpot? Spot,
    string? WrittenBeside = null, string? ExpectedBeside = null, string? OtherReading = null);

/// <param name="Outside">The lines of the copy that answer no question.</param>
/// <param name="Sheet">The name of the worksheet of this pupil. Null when the assignment has a single one.</param>
/// <param name="IsSheetSure">False until the teacher confirms a worksheet that the copy does not tell.</param>
public sealed record GradedMaths(IReadOnlyList<GradedQuestion> Questions, IReadOnlyList<string> Outside, string? Sheet = null, bool IsSheetSure = true)
{
    /// <summary>Reads what <see cref="Format"/> wrote in the database.</summary>
    public static GradedMaths Parse(string maths) => JsonSerializer.Deserialize<GradedMaths>(maths)!;

    public string Format() => JsonSerializer.Serialize(this);
}
