using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TeacherCorrector.Api.Contracts;
using TeacherCorrector.Api.Data;
using TeacherCorrector.Api.Foundry;
using TeacherCorrector.Api.Grading;
using TeacherCorrector.Api.Services;

namespace TeacherCorrector.Api.Reading;

/// <summary>Lets a teacher correct how a page of maths was cut. Only the zones that change are read again.</summary>
public sealed class PageZoneService(AppDbContext db, SchoolAccess access, GradingLock gradings, IPageStore store, TextProposals proposals, MathsZoneReader reader, IOptions<FoundryOptions> options)
{
    /// <summary>Each one is a call to the chat model.</summary>
    private const int MaxReadZones = 8;

    /// <summary>In fractions of the page: a smaller zone holds no answer.</summary>
    private const double MinSide = 0.01;

    private static readonly string NoLines = ReadingText.Format([]);

    public async Task ChangeAsync(int pageId, PageZonesRequest request, CancellationToken ct)
    {
        var page = await access.PageAsync(pageId, ct);
        var assignment = await access.Submissions.Where(s => s.Id == page.SubmissionId).Select(s => new { s.Assignment!.Kind, s.Assignment.Classroom!.TeacherId }).SingleAsync(ct);
        if (assignment.Kind != AssignmentKind.Maths) throw SchoolException.Conflict("Seules les copies de maths ont des cadres.");
        if (page.ReadingStatus is not (ReadingStatus.Done or ReadingStatus.Checked)) throw SchoolException.Conflict("Cette page n'a pas encore été lue.");
        var zones = MathsZoning.Sort(request.Zones.Select(z => z.ToZone()).Distinct());
        Check(zones);
        await gradings.CheckAsync(g => g.SubmissionId == page.SubmissionId, ct);

        var formerText = await db.PageReadings.Where(r => r.PageId == pageId).Select(r => r.Zones).SingleAsync(ct);
        if (Known(formerText).SequenceEqual(zones)) return;
        var former = formerText is null ? [] : ZoneText.Parse(formerText);
        var read = await ReadAsync(assignment.TeacherId, page, zones, former, ct);
        await SaveAsync(page, formerText, zones, new(former, zones, read), ct);
    }

    /// <summary>The zones kept with a reading. Before they were kept, the page counts as a single one: any change reads it again.</summary>
    public static IReadOnlyList<PageZone> Known(string? zones) => zones is null ? [PageZone.Whole] : ZoneText.Parse(zones);

    private static void Check(IReadOnlyList<PageZone> zones)
    {
        if (!zones.Any(z => z.IsWork)) throw SchoolException.Invalid("Gardez au moins un cadre autour des réponses de l'élève.");
        if (zones.Count(z => z.IsRead) > MaxReadZones) throw SchoolException.Invalid($"Une page peut avoir {MaxReadZones} cadres à lire au plus. Regroupez des réponses dans un même cadre.");
        if (zones.Any(z => z.Place.Width < MinSide || z.Place.Height < MinSide)) throw SchoolException.Invalid("Un cadre est trop petit. Agrandissez-le ou supprimez-le.");
    }

    /// <summary>The lines of the zones that were not there before, by their number.</summary>
    private async Task<Dictionary<int, IReadOnlyList<IReadOnlyList<ReadWord>>>> ReadAsync(string teacherId, SubmissionPage page, IReadOnlyList<PageZone> zones, IReadOnlyList<PageZone> former, CancellationToken ct)
    {
        List<PageZone> changed = [.. zones.Where(z => z.IsRead).Except(former)];
        if (changed.Count == 0) return [];
        proposals.CheckConfigured();
        var photo = new PagePhoto(() => store.OpenRead(page.StorageKey), page.ContentType);
        var drawn = await MathsZoning.DrawAsync(photo, zones, changed, ct) ?? throw SchoolException.Conflict("Cette photo ne peut pas être découpée. Prenez-en une autre.");
        return await proposals.AskAsync(teacherId, ReadAllAsync, options.Value.ReadingTimeoutSeconds, ct, "Les cadres n'ont pas pu être relus. Rien n'a changé : réessayez dans un instant.");

        async Task<Dictionary<int, IReadOnlyList<IReadOnlyList<ReadWord>>>> ReadAllAsync(CancellationToken limit)
        {
            var numbers = zones.Index().ToDictionary(z => z.Item, z => z.Index);
            var read = await Task.WhenAll(drawn.Select(zone => reader.ReadAsync(zone, numbers[zone.Zone], limit)));
            return drawn.Zip(read).ToDictionary(z => numbers[z.First.Zone], z => z.Second);
        }
    }

    private async Task SaveAsync(SubmissionPage page, string? formerText, IReadOnlyList<PageZone> zones, ZonedLines lines, CancellationToken ct)
    {
        // Read again now: the teacher may have corrected other words while the zones were being read.
        var reading = await db.PageReadings.SingleOrDefaultAsync(r => r.PageId == page.Id, ct);
        if (reading is null || reading.Zones != formerText) throw SchoolException.Conflict("Les cadres de cette page ont changé entre-temps. Rechargez la page.");
        await gradings.RemoveAsync(g => g.SubmissionId == page.SubmissionId, ct);
        // Without its former zones, nothing tells where a line was read: the whole text is replaced.
        reading.Lines = lines.Replace(formerText is null ? NoLines : reading.Lines);
        reading.OriginalLines = formerText is null || reading.OriginalLines is not { } original ? reading.Lines : lines.Replace(original);
        reading.Zones = ZoneText.Format(zones);
        page.ReadingStatus = ReadingStatus.Done;
        await db.SaveChangesAsync(ct);
    }
}
