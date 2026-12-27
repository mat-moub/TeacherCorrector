namespace TeacherCorrector.Api.Reading;

/// <summary>Reads one zone of a page of maths again, with the two readers of the page. Here both look at the zone alone.</summary>
public sealed class MathsZoneReader(IMathsReader mainReader, [FromKeyedServices(ReaderRole.MathsSecond)] IPageReader secondReader)
{
    /// <param name="zone">The zone to read.</param>
    /// <param name="number">Its number on the page.</param>
    /// <param name="ct">Cancelled with the request, or when the reading takes too long.</param>
    public async Task<IReadOnlyList<IReadOnlyList<ReadWord>>> ReadAsync(ZonePhoto zone, int number, CancellationToken ct)
    {
        // What is printed is only set aside: there is nothing to check in it.
        var (main, second) = (mainReader.ReadAsync(zone.Photo, ct), zone.Zone.IsWork ? secondReader.ReadAsync(zone.Photo, ct) : Task.FromResult<IReadOnlyList<IReadOnlyList<SeenWord>>>([]));
        await Task.WhenAll(main, second);
        return MathsComparison.Compare([.. (await main).In(zone.Zone, number)], [.. (await second).Select(line => line.Select(word => word with { Place = word.Place?.Inside(zone.Part) }).ToList())]);
    }
}
