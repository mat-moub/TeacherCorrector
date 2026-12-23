using TeacherCorrector.Api.Grading;

namespace TeacherCorrector.Api.Contracts;

/// <summary>The class average of a dictation, out of 20 whatever its scale.</summary>
/// <param name="Copies">The approved scores it rests on.</param>
public sealed record DictationAverageDto(int AssignmentId, string Title, DateOnly GivenOn, decimal Average, int Copies);

public sealed record MistakeCountDto(MistakeCategory Category, int Count);

/// <summary>A pupil in the last dictations graded. Scores are out of 20.</summary>
/// <param name="Latest">Their score in the last one. Null without an approved score there.</param>
/// <param name="FrequentMistake">Null when no mistake was counted.</param>
public sealed record StudentResultDto(int Id, string FirstName, string LastName, decimal? Latest, decimal? Average, MistakeCategory? FrequentMistake);

/// <summary>What the approved scores say about a class.</summary>
/// <param name="GradedDictations">Those with at least one approved score, since the beginning.</param>
/// <param name="Dictations">The last of them, the oldest first. The mistakes and the results of the pupils come from these.</param>
/// <param name="Mistakes">The counted ones by kind, the most frequent first.</param>
public sealed record ClassDashboardDto(ClassroomDto Classroom, int GradedDictations, IReadOnlyList<DictationAverageDto> Dictations,
    IReadOnlyList<MistakeCountDto> Mistakes, IReadOnlyList<StudentResultDto> Students);
