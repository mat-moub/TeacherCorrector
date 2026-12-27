using Microsoft.Extensions.Options;
using TeacherCorrector.Api.Foundry;

namespace TeacherCorrector.Api.Reading;

/// <summary>
/// Reads a page of maths with two readers, and points out the numbers and signs to check. The main one reads each zone
/// alone. The second one reads the whole page, and so finds the answers that no zone holds.
/// </summary>
public sealed class MathsPageReader(
    MathsZoning zoning,
    IMathsReader mainReader,
    [FromKeyedServices(ReaderRole.MathsSecond)] IPageReader secondReader,
    IOptions<FoundryOptions> options) : IAssignmentReader
{
    public async Task<PageContent> ReadAsync(PagePhoto photo, CancellationToken ct)
    {
        var zoned = await zoning.CutAsync(photo, ct);
        var (parts, seen) = await FoundryCall.LimitAsync(limit => ReadTwiceAsync(zoned, limit), options.Value.ReadingTimeoutSeconds, ct);

        // The second reader does not see the blank worksheets: comparing them would take away what answers the pupil's lines.
        return new([.. MathsComparison.Compare(LinesOf(parts, isWork: true), seen), .. MathsComparison.Compare(LinesOf(parts, isWork: false), [])],
            zoned.Name ?? parts.Select(p => p.Page.Name).FirstOrDefault(name => name is not null));
    }

    private async Task<(IReadOnlyList<ReadZone> Parts, IReadOnlyList<IReadOnlyList<SeenWord>> Seen)> ReadTwiceAsync(ZonedPhoto zoned, CancellationToken ct)
    {
        var (main, second) = (Task.WhenAll(zoned.Zones.Select(ReadZoneAsync)), secondReader.ReadAsync(zoned.Page, ct));
        await Task.WhenAll(main, second);
        return (await main, await second);

        async Task<ReadZone> ReadZoneAsync(ZonePhoto part) => new(part.Zone, await mainReader.ReadAsync(part.Photo, ct));
    }

    /// <summary>What is printed on a blank worksheet is set aside: the teacher can still put it back, if the pupil wrote there.</summary>
    private static IReadOnlyList<MathsLine> LinesOf(IReadOnlyList<ReadZone> parts, bool isWork) =>
        [.. parts.Where(p => p.Zone.IsWork == isWork).SelectMany(p => p.Page.Lines.Select(line => Place(line, p.Zone)))];

    private static MathsLine Place(MathsLine line, PageZone zone) =>
        line with { Label = MathsLabel.Complete(line.Label, zone.Exercise), IsQuestion = line.IsQuestion && zone.IsWork };

    private sealed record ReadZone(PageZone Zone, MathsPage Page);
}
