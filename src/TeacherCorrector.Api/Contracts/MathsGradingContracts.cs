using System.ComponentModel.DataAnnotations;
using TeacherCorrector.Api.Grading;

namespace TeacherCorrector.Api.Contracts;

/// <param name="Outside">The lines of the copy that answer no question.</param>
/// <param name="Right">The right answers, out of the <paramref name="Counted"/> questions.</param>
/// <param name="HasCareBonus">The point for the care is given.</param>
/// <param name="IsApproved">The teacher made the score final: it is refused any change until it is reopened.</param>
public sealed record MathsGradingDto(IReadOnlyList<GradedQuestion> Questions, IReadOnlyList<string> Outside, int Right, int Counted, bool HasCareBonus,
    decimal Score, int MaxScore, bool IsApproved);

public sealed record QuestionRequest([Required, StringLength(10)] string Label, bool IsRight);

/// <param name="Questions">Only the questions that change.</param>
public sealed record MathsGradingRequest(bool HasCareBonus, [Required, MaxLength(500)] IReadOnlyList<QuestionRequest> Questions);
