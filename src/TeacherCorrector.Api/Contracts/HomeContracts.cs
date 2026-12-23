using TeacherCorrector.Api.Data;

namespace TeacherCorrector.Api.Contracts;

/// <summary>What copies can be waiting for, in the order of the work.</summary>
public enum HomeTaskKind
{
    /// <summary>Copies whose pupil is not known.</summary>
    Assign,

    /// <summary>Copies whose reading is to be checked.</summary>
    Check,

    /// <summary>Dictations whose score is not approved.</summary>
    Grade,

    /// <summary>Copies that could not be read.</summary>
    Retry,

    /// <summary>Copies of the last assignment that have not arrived.</summary>
    Send
}

/// <summary>The copies waiting for the same thing, and where to start: the most recent assignment.</summary>
/// <param name="Copies">In all the assignments.</param>
/// <param name="StudentId">The first pupil to open. Null when the work starts on the page of the assignment.</param>
/// <param name="OtherAssignments">How many more assignments have such copies.</param>
public sealed record HomeTaskDto(HomeTaskKind Kind, int Copies, int AssignmentId, string AssignmentTitle, string ClassroomName, int? StudentId, int OtherAssignments);

/// <param name="IsMine">False for a class of another teacher of the school one heads.</param>
/// <param name="Averages">Those of the last dictations graded, the oldest first.</param>
public sealed record ClassroomSummaryDto(int Id, string Name, SchoolLevel Level, string TeacherName, bool IsMine, int Students, IReadOnlyList<DictationAverageDto> Averages);

/// <param name="Tasks">For the classes of the person asking only: the head of a school does not grade for its teachers.</param>
/// <param name="CopiesBeingRead">They will be waiting for something in a moment.</param>
/// <param name="HasCopies">Whether a copy was ever sent for one of their classes.</param>
public sealed record HomeDto(IReadOnlyList<HomeTaskDto> Tasks, int CopiesBeingRead, bool HasCopies, IReadOnlyList<ClassroomSummaryDto> Classrooms);
