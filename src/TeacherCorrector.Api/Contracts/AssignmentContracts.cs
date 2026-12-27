using System.ComponentModel.DataAnnotations;
using TeacherCorrector.Api.Data;

namespace TeacherCorrector.Api.Contracts;

/// <param name="Received">Students whose copy has arrived.</param>
/// <param name="IsExample">Given to practice: it receives no other copy.</param>
public sealed record AssignmentDto(int Id, string Title, AssignmentKind Kind, DateOnly GivenOn, int MaxScore, int ClassroomId, string ClassroomName,
    int Students, int Received, bool IsExample);

/// <param name="IsApproved">False while the score is only proposed.</param>
public sealed record CopyScore(decimal Value, bool IsApproved);

/// <param name="CopyId">Null until a page arrives.</param>
/// <param name="Reading">Where the reading of the whole copy stands. Null without a page, or while reading is not set up.</param>
/// <param name="Score">Null until the copy is graded.</param>
public sealed record CopyDto(int? CopyId, int StudentId, string FirstName, string LastName, SubmissionStatus? Status, ReadingStatus? Reading, CopyScore? Score,
    IReadOnlyList<int> PageIds);

/// <summary>A copy whose pupil is not known yet: it waits to be read, or for the teacher to choose.</summary>
/// <param name="FirstName">The first name read on the copy. Null when none was.</param>
/// <param name="SuggestedStudentId">The pupil without a copy whose name is the closest.</param>
public sealed record UnassignedCopyDto(int CopyId, string? FirstName, string? LastName, int? SuggestedStudentId, ReadingStatus? Reading, IReadOnlyList<int> PageIds);

/// <param name="Results">Null until a first score is approved.</param>
/// <param name="IsReadingPaused">Pages wait to be read until the teacher of the class has credits again.</param>
/// <param name="AreStarsOptional">In maths, the questions marked with a star do not count.</param>
/// <param name="Questions">What will be graded in maths. Empty for a dictation.</param>
public sealed record AssignmentDetailDto(AssignmentDto Assignment, string ReferenceText, IReadOnlyList<CopyDto> Copies, IReadOnlyList<UnassignedCopyDto> Unassigned,
    AssignmentResultsDto? Results, bool IsReadingPaused, bool AreStarsOptional, IReadOnlyList<QuestionDto> Questions);

/// <summary>A question found in the expected answers of a maths assignment.</summary>
/// <param name="Sheet">The name of its worksheet. Null when the assignment has a single one.</param>
/// <param name="IsDoubtful">The answer typed is not worth its own calculation.</param>
public sealed record QuestionDto(string? Sheet, string Label, bool IsStarred, bool IsDoubtful);

/// <summary>The pupil a copy belongs to.</summary>
/// <param name="StudentId">A pupil of the class. Null to add one, whose first name is then required.</param>
public sealed record CopyStudentRequest(int? StudentId, [StringLength(100)] string? FirstName, [StringLength(100)] string? LastName);

/// <param name="ClassroomId">Set at creation; a later change is ignored, since the copies belong to that class.</param>
public sealed record AssignmentRequest([Required, StringLength(200)] string Title, AssignmentKind Kind, DateOnly GivenOn,
    [StringLength(20000)] string? ReferenceText, [Range(1, 100)] int MaxScore, int ClassroomId, bool AreStarsOptional = false);

/// <summary>A dictated text to read over before it is saved with the assignment.</summary>
public sealed record ReferenceTextDto(string Text);
