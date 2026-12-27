using System.ComponentModel.DataAnnotations;
using TeacherCorrector.Api.Grading;

namespace TeacherCorrector.Api.Contracts;

/// <param name="Outside">The lines of the copy that answer no question.</param>
/// <param name="Right">The right answers, out of the <paramref name="Counted"/> questions.</param>
/// <param name="HasCareBonus">The point for the care is given.</param>
/// <param name="IsApproved">The teacher made the score final: it is refused any change until it is reopened.</param>
/// <param name="Sheet">The name of the worksheet that this copy is graded with. Null when the assignment has a single one.</param>
/// <param name="IsSheetSure">False when the copy does not tell its worksheet: the teacher has to confirm it.</param>
/// <param name="Sheets">The names of the worksheets of the assignment. Empty when it has a single one.</param>
public sealed record MathsGradingDto(IReadOnlyList<GradedQuestion> Questions, IReadOnlyList<string> Outside, int Right, int Counted, bool HasCareBonus,
    decimal Score, int MaxScore, bool IsApproved, string? Sheet, bool IsSheetSure, IReadOnlyList<string> Sheets);

/// <param name="Sheet">One of the names given with the grading.</param>
public sealed record SheetRequest([Required, StringLength(20)] string Sheet);

public sealed record QuestionRequest([Required, StringLength(10)] string Label, bool IsRight);

/// <param name="Questions">Only the questions that change.</param>
public sealed record MathsGradingRequest(bool HasCareBonus, [Required, MaxLength(500)] IReadOnlyList<QuestionRequest> Questions);
