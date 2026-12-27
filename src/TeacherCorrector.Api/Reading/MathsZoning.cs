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

    private static async Task<PagePhoto?> DrawWholeAsync(PagePhoto photo, CancellationToken ct)
    {
        using var pixels = await PhotoPixels.OpenAsync(photo, ct);
        return pixels?.Draw(WordPlace.WholePhoto, [], [], pixels.LongestSide(ChatSide));
    }

    /// <summary>Null when the zones do not tell where the pupil's work is.</summary>
    private static async Task<ZonedPhoto?> CutAsync(PagePhoto photo, PageZones found, CancellationToken ct)
    {
        List<PageZone> read = [.. found.Zones.Where(z => z.IsWork || z.Kind == ZoneKind.BlankSheet).OrderBy(z => z.Place.Top).ThenBy(z => z.Place.Left)];
        if (!read.Exists(z => z.IsWork) || read.Count > MaxZones) return null;
        using var pixels = await PhotoPixels.OpenAsync(photo, ct);
        if (pixels is null) return null;
        List<PageZone> misleading = [.. found.Zones.Where(z => z.IsMisleading)];
        var page = misleading.Count == 0
            ? photo
            : pixels.Draw(WordPlace.WholePhoto, Places(misleading), Places(read.Where(z => z.IsWork)), pixels.LongestSide(PageSide));
        return new(found.Name, page, [.. read.Select(zone => new ZonePhoto(zone, DrawZone(zone)))]);

        PagePhoto DrawZone(PageZone zone) =>
            pixels.Draw(Frame(zone), Places(read.Union(misleading).Where(other => other != zone)), [zone.Place], ChatSide);
    }

    /// <summary>A handwritten line is followed to the edge of the photo: the model often cuts its end.</summary>
    private static WordPlace Frame(PageZone zone)
    {
        var frame = zone.Place.Widen(SideMargin, EndMargin);
        return zone.Kind == ZoneKind.Answers ? frame with { Width = 1 - frame.Left } : frame;
    }

    private static IEnumerable<WordPlace> Places(IEnumerable<PageZone> zones) => zones.Select(z => z.Place);

    [LoggerMessage(Level = LogLevel.Warning, Message = "A page of maths is read whole, without its zones: {Error} ({Status})")]
    private partial void LogNotCut(string error, System.Net.HttpStatusCode? status);
}
