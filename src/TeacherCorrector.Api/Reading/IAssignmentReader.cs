using TeacherCorrector.Api.Foundry;

namespace TeacherCorrector.Api.Reading;

/// <param name="Name">The pupil's name, when it was found on the page.</param>
public sealed record PageContent(IReadOnlyList<IReadOnlyList<ReadWord>> Lines, PupilName? Name);

/// <summary>Reads the pages of one kind of assignment, and points out what the teacher has to check.</summary>
public interface IAssignmentReader
{
    /// <summary>Reads one page.</summary>
    /// <exception cref="HttpRequestException">The page could not be read.</exception>
    Task<PageContent> ReadAsync(PagePhoto photo, CancellationToken ct);
}
