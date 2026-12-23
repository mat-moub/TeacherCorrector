using System.ComponentModel.DataAnnotations;
using TeacherCorrector.Api.Grading;

namespace TeacherCorrector.Api.Contracts;

/// <param name="IsWithinLength">False after the length asked of the pupil: a mistake there never counts.</param>
/// <param name="Spot">Where the word is on the photos, to show it. Null for a forgotten word.</param>
/// <param name="Reading">What was read there, to correct it. Null for a forgotten word.</param>
public sealed record GradedWordDto(string? Written, string? Expected, Mistake? Mistake, bool IsWithinLength, WordSpot? Spot, WordReading? Reading);

/// <summary>What the pupil really wrote, where the reading was wrong.</summary>
/// <param name="Text">Empty when they wrote nothing there.</param>
/// <param name="FormerText">The reading that the teacher had in front of them.</param>
public sealed record WordRewriteRequest([Required(AllowEmptyStrings = true), StringLength(100)] string Text, [Required, StringLength(1000)] string FormerText);

/// <param name="TextWords">The words of the whole dictated text.</param>
/// <param name="Length">The words asked of this pupil: the whole text, or its beginning.</param>
/// <param name="CountedMistakes">The mistakes that lower the score.</param>
/// <param name="IsApproved">The teacher made the score final: it is refused any change until it is reopened.</param>
public sealed record GradingDto(IReadOnlyList<GradedWordDto> Words, IReadOnlyList<string> Outside, int TextWords, int Length, bool HasCareBonus,
    int CountedMistakes, decimal Score, int MaxScore, int Percent, bool IsApproved);

/// <param name="Position">The place of the word in the grading received.</param>
public sealed record MistakeRequest(int Position, MistakeCategory? Category, bool IsCounted);

/// <param name="Mistakes">Only the mistakes that change.</param>
public sealed record GradingRequest([Range(1, int.MaxValue)] int Length, bool HasCareBonus, [Required, MaxLength(5000)] IReadOnlyList<MistakeRequest> Mistakes);
