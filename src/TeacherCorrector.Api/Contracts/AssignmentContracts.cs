using System.ComponentModel.DataAnnotations;
using TeacherCorrector.Api.Data;

namespace TeacherCorrector.Api.Contracts;

/// <param name="Received">Students whose copy has arrived.</param>
public sealed record AssignmentDto(int Id, string Title, AssignmentKind Kind, DateOnly GivenOn, int MaxScore, int ClassroomId, string ClassroomName,
    int Students, int Received);

/// <param name="IsApproved">False while the score is only proposed.</param>
public sealed record CopyScore(decimal Value, bool IsApproved);

/// <param name="Reading">Where the reading of the whole copy stands. Null without a page, or while reading is not set up.</param>
/// <param name="Score">Null until the copy is graded.</param>
public sealed record CopyDto(int StudentId, string FirstName, string LastName, SubmissionStatus? Status, ReadingStatus? Reading, CopyScore? Score,
    IReadOnlyList<int> PageIds);

public sealed record AssignmentDetailDto(AssignmentDto Assignment, string ReferenceText, IReadOnlyList<CopyDto> Copies);

/// <param name="ClassroomId">Set at creation; a later change is ignored, since the copies belong to that class.</param>
public sealed record AssignmentRequest([Required, StringLength(200)] string Title, AssignmentKind Kind, DateOnly GivenOn,
    [StringLength(20000)] string? ReferenceText, [Range(1, 100)] int MaxScore, int ClassroomId);
