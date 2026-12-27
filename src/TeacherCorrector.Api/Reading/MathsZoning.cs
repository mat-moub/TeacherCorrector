using Microsoft.Extensions.Options;
using TeacherCorrector.Api.Foundry;

namespace TeacherCorrector.Api.Reading;

/// <summary>
/// Cuts a page of maths into the zones to read, each one alone. Whatever goes wrong, the page is read whole: the teacher
/// has more to check, but nothing is lost.
/// </summary>
public sealed partial class MathsZoning(IZoneFinder finder, IOptions<FoundryOptions> options, ILogger<MathsZoning> logger)
{
    /// <summary>Each zone is one more call: with more of them, the page was cut wrongly.</summary>
    private const int MaxZones = 8;

    /// <summary>What the chat model looks at. A small zone enlarged to it is read better.</summary>
    private const int ChatSide = 2048;

    /// <summary>Of the page without its worksheets: enough for the smallest writing, without filling the memory of the server.</summary>
    private const int PageSide = 3000;

    /// <summary>The model often cuts the letter of a question at the start of its line.</summary>
    private const double SideMargin = 0.03;

    /// <summary>Less than between the lines: a wider one would show those of the next zone.</summary>
    private const double EndMargin = 0.012;

    public async Task<ZonedPhoto> CutAsync(PagePhoto photo, CancellationToken ct)
    {
        try
        {
            if (await DrawWholeAsync(photo, ct) is not { } upright) return ZonedPhoto.Whole(photo);
            var found = await FoundryCall.LimitAsync(limit => finder.FindAsync(upright, limit), options.Value.ChatTimeoutSeconds, ct);
            return await CutAsync(photo, found, ct) ?? ZonedPhoto.Whole(photo) with { Name = found.Name };
        }
        catch (Exception e) when (FoundryCall.IsUnanswered(e, ct))
        {
            LogNotCut(e.GetType().Name, (e as HttpRequestException)?.StatusCode);
        }
        catch (Exception e) when (e is TypeInitializationException or DllNotFoundException)
        {
            // The drawing library is made for one system: a server without it still reads the copies.
            LogNotCut(e.GetType().Name, null);
        }

        return ZonedPhoto.Whole(photo);
    }

    /// <summary>Every zone of a photo, those to read first. Empty when the photo cannot be decoded.</summary>
    /// <exception cref="HttpRequestException">The service did not give a usable answer.</exception>
    public async Task<IReadOnlyList<PageZone>> FindAsync(PagePhoto photo, CancellationToken ct) =>
        await DrawWholeAsync(photo, ct) is { } upright ? Arrange((await finder.FindAsync(upright, ct)).Zones) : [];

    /// <summary>What is shown of a zone to its reader.</summary>
    public static WordPlace WithMargins(PageZone zone) => zone.Place.Widen(SideMargin, EndMargin);

    /// <summary>Draws some zones again, framed by the teacher. Null when the photo cannot be cut.</summary>
    /// <param name="photo">The whole page.</param>
    /// <param name="zones">Every zone of the page.</param>
    /// <param name="drawn">Those to draw.</param>
    /// <param name="ct">Cancelled with the request.</param>
    public static async Task<IReadOnlyList<ZonePhoto>?> DrawAsync(PagePhoto photo, IReadOnlyList<PageZone> zones, IEnumerable<PageZone> drawn, CancellationToken ct)
    {
        using var pixels = await PhotoPixels.OpenAsync(photo, ct);
        return pixels is null ? null : [.. drawn.Select(zone => Draw(pixels, zone, zone.Place, zones))];
    }

    /// <summary>Those to read first, from top to bottom.</summary>
    public static IReadOnlyList<PageZone> Sort(IEnumerable<PageZone> zones) => [.. zones.OrderByDescending(z => z.IsRead).ThenBy(z => z.Place.Top).ThenBy(z => z.Place.Left)];

    private static IReadOnlyList<PageZone> Arrange(IReadOnlyList<PageZone> found) => Sort(found.Select(zone => zone.Kind == ZoneKind.Answers ? Lengthen(zone, found) : zone));

    private static async Task<PagePhoto?> DrawWholeAsync(PagePhoto photo, CancellationToken ct)
    {
        using var pixels = await PhotoPixels.OpenAsync(photo, ct);
        return pixels?.Draw(WordPlace.WholePhoto, [], [], pixels.LongestSide(ChatSide));
    }

    /// <summary>Null when the zones do not tell where the pupil's work is.</summary>
    private static async Task<ZonedPhoto?> CutAsync(PagePhoto photo, PageZones found, CancellationToken ct)
    {
        var zones = Arrange(found.Zones);
        List<PageZone> read = [.. zones.Where(z => z.IsRead)];
        if (!read.Exists(z => z.IsWork) || read.Count > MaxZones) return null;
        using var pixels = await PhotoPixels.OpenAsync(photo, ct);
        if (pixels is null) return null;
        List<PageZone> misleading = [.. zones.Where(z => z.IsMisleading)];
        var page = misleading.Count == 0
            ? photo
            : pixels.Draw(WordPlace.WholePhoto, Places(misleading), Places(read.Where(z => z.IsWork)), pixels.LongestSide(PageSide));
        return new(found.Name, page, [.. read.Select(zone => Draw(pixels, zone, WithMargins(zone), zones))], zones);
    }

    /// <summary>What another zone holds is hidden: it would be read twice, or in the place of the pupil's answer.</summary>
    private static ZonePhoto Draw(PhotoPixels pixels, PageZone zone, WordPlace part, IReadOnlyList<PageZone> zones) =>
        new(zone, part, pixels.Draw(part, Places(zones.Where(other => other != zone && (other.IsRead || other.IsMisleading))), [zone.Place], ChatSide));

    /// <summary>
    /// A handwritten line is followed to the next zone beside it, or to the edge of the photo: the model often cuts its end.
    /// </summary>
    private static PageZone Lengthen(PageZone zone, IReadOnlyList<PageZone> zones)
    {
        var (top, bottom, right) = (zone.Place.Top + EndMargin, zone.Place.Top + zone.Place.Height - EndMargin, zone.Place.Left + zone.Place.Width);
        var end = zones.Select(z => z.Place).Where(p => p.Top < bottom && p.Top + p.Height > top && p.Left + p.Width > right).Select(p => Math.Max(p.Left, right)).DefaultIfEmpty(1).Min();
        return zone with { Place = zone.Place.Union(new(end, zone.Place.Top, 0, 0)) };
    }

    private static IEnumerable<WordPlace> Places(IEnumerable<PageZone> zones) => zones.Select(z => z.Place);

    [LoggerMessage(Level = LogLevel.Warning, Message = "A page of maths is read whole, without its zones: {Error} ({Status})")]
    private partial void LogNotCut(string error, System.Net.HttpStatusCode? status);
}
