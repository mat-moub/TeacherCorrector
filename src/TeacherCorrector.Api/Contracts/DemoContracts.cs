namespace TeacherCorrector.Api.Contracts;

/// <summary>A trial without an account.</summary>
/// <param name="AssignmentId">Its only dictation.</param>
/// <param name="EndsAtUtc">When everything in it is erased.</param>
public sealed record DemoDto(int AssignmentId, int PhotosLeft, DateTime EndsAtUtc);
