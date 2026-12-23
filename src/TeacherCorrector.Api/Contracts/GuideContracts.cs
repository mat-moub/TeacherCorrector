namespace TeacherCorrector.Api.Contracts;

/// <summary>How far the person asking is in the discovery of each feature.</summary>
public sealed record GuidesDto(DictationGuideDto Dictation, ClassroomGuideDto Classroom);

/// <summary>Prepare the dictation, photograph the copies, check what was read, approve the score.</summary>
/// <param name="Followed">The dictation the guide is about. Null before the first one.</param>
public sealed record DictationGuideDto(int StepsDone, bool IsHidden, FollowedDictationDto? Followed)
{
    public const int Steps = 4;
}

/// <param name="TextWords">0 while the dictated text is missing.</param>
/// <param name="StudentId">The first pupil whose copy waits for the next step. Null when it has to be found on the page of the assignment.</param>
/// <param name="IsReading">All the copies are still being read.</param>
public sealed record FollowedDictationDto(int AssignmentId, string Title, string ClassroomName, int TextWords, bool IsExample, int? StudentId, bool IsReading);

/// <summary>Create the class, add the pupils, read what the scores say.</summary>
/// <param name="Followed">The class the guide is about. Null before the first one.</param>
public sealed record ClassroomGuideDto(int StepsDone, bool IsHidden, FollowedClassroomDto? Followed)
{
    public const int Steps = 3;
}

public sealed record FollowedClassroomDto(int Id, string Name, int Students);
