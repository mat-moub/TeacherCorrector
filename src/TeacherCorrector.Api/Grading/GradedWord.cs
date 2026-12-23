using System.Text.Json;

namespace TeacherCorrector.Api.Grading;

/// <summary>The kinds of mistakes teachers mark on a dictation, by a letter: H, O, A, C, M, P, I and N.</summary>
public enum MistakeCategory
{
    Homophone,
    Spelling,
    Agreement,
    Conjugation,
    Capital,
    Punctuation,

    /// <summary>An infinitive written for a past participle, or the reverse.</summary>
    Participle,

    /// <summary>The pupil wrote nothing for the dictated word.</summary>
    Missing
}

/// <param name="Category">Null while nobody has told the kind of the mistake.</param>
/// <param name="IsCounted">False for a mistake that is reported without changing the score.</param>
public sealed record Mistake(MistakeCategory? Category, bool IsCounted);

/// <summary>A word or a punctuation mark of the dictation, next to what the pupil wrote.</summary>
/// <param name="Written">Null when the pupil wrote nothing.</param>
/// <param name="Expected">Null when the pupil added something. Two words when the pupil joined them.</param>
/// <param name="Mistake">Null when the pupil is right.</param>
/// <param name="Spot">Null when the pupil wrote nothing, and in the gradings made before spots existed.</param>
public sealed record GradedWord(string? Written, string? Expected, Mistake? Mistake, WordSpot? Spot = null);

/// <param name="Outside">What stands before and after the dictation on the copy: name, date, title.</param>
public sealed record ComparedDictation(IReadOnlyList<GradedWord> Words, IReadOnlyList<string> Outside)
{
    /// <summary>Reads what <see cref="Format"/> wrote in the database.</summary>
    public static ComparedDictation Parse(string dictation) => JsonSerializer.Deserialize<ComparedDictation>(dictation)!;

    public string Format() => JsonSerializer.Serialize(this);
}
