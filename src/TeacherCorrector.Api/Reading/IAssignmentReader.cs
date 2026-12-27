using TeacherCorrector.Api.Foundry;

namespace TeacherCorrector.Api.Reading;

/// <param name="Name">The pupil's name, when it was found on the page.</param>
/// <param name="Zones">How the page was cut. Null when it is always read whole.</param>
public sealed record PageContent(IReadOnlyList<IReadOnlyList<ReadWord>> Lines, PupilName? Name, IReadOnlyList<PageZone>? Zones = null);

/// <summary>Reads the pages of one kind of assignment, and points out what the teacher has to check.</summary>
public interface IAssignmentReader
{
    /// <summary>Reads one page.</summary>
    /// <exception cref="HttpRequestException">The page could not be read.</exception>
    Task<PageContent> ReadAsync(PagePhoto photo, CancellationToken ct);
}
