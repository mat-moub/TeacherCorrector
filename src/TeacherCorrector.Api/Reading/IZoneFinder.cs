using TeacherCorrector.Api.Foundry;

namespace TeacherCorrector.Api.Reading;

/// <summary>Finds the parts of a page before it is read: the pupil's answers, the worksheets, and what is around them.</summary>
public interface IZoneFinder
{
    /// <summary>Finds the zones of one page.</summary>
    /// <param name="photo">Upright: its pixels are stored as they are shown.</param>
    /// <exception cref="HttpRequestException">The service did not give a usable answer.</exception>
    Task<PageZones> FindAsync(PagePhoto photo, CancellationToken ct);
}
