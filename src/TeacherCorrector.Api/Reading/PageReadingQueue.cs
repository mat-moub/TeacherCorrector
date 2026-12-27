using Microsoft.EntityFrameworkCore;
using TeacherCorrector.Api.Credits;
using TeacherCorrector.Api.Data;
using TeacherCorrector.Api.Services;

namespace TeacherCorrector.Api.Reading;

/// <summary>
/// The pages waiting to be read. The queue is the database itself, so a restart loses nothing. It works for the
/// application and not for a user: this is the one place that reaches pages without <see cref="SchoolAccess"/>.
/// The pages of a teacher without credit wait, untouched.
/// </summary>
public sealed class PageReadingQueue(AppDbContext db, IPageStore store, IServiceProvider services, CreditService credits,
    TimeProvider clock, ILogger<PageReadingQueue> logger)
{
    /// <summary>Accepted when a page is sent, but unknown to Document Intelligence: trying again would not help.</summary>
    private const string UnreadableType = "image/webp";

    /// <summary>After this, a reading that was started is taken for lost, with the application that ran it.</summary>
    private static readonly TimeSpan LostAfter = TimeSpan.FromMinutes(10);

    /// <summary>The wait after each failed attempt; the attempt that follows the last one is final.</summary>
    private static readonly TimeSpan[] RetryDelays = [TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(3), TimeSpan.FromMinutes(10), TimeSpan.FromMinutes(30)];

    /// <summary>Reads the next page, if there is one.</summary>
    /// <returns>Whether there was a page to read, even if its reading failed.</returns>
    public async Task<bool> ReadNextAsync(CancellationToken ct)
    {
        await GiveUpLostPagesAsync(ct);
        if (await TakeNextAsync(ct) is not { } page) return false;
        try
        {
            if (page.ContentType == UnreadableType) await FailAsync(page, ct);
            else await SaveAsync(page, await ReadAsync(page, ct), ct);
        }
        catch (Exception e) when (!ct.IsCancellationRequested)
        {
            // Whatever the cause, one page must not stop the others. A result that cannot be saved counts as a failure too.
            logger.LogWarning(e, "Page {PageId} could not be read, attempt {Attempt}", page.Id, page.ReadingAttempts);
            await PostponeAsync(page, ct);
        }

        return true;
    }

    /// <summary>The pages whose last attempt was lost with the application that ran it: they would otherwise start again forever.</summary>
    private Task GiveUpLostPagesAsync(CancellationToken ct)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        return db.SubmissionPages.Where(p => p.ReadingStatus == ReadingStatus.Pending && p.ReadingAttempts > RetryDelays.Length && p.ReadAfterUtc <= now)
            .ExecuteUpdateAsync(set => set.SetProperty(p => p.ReadingStatus, ReadingStatus.Failed), ct);
    }

    private async Task<SubmissionPage?> TakeNextAsync(CancellationToken ct)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var exhausted = await credits.ExhaustedTeacherIdsAsync(ct);
        var page = await db.SubmissionPages.Where(p => p.ReadingStatus == ReadingStatus.Pending && (p.ReadAfterUtc == null || p.ReadAfterUtc <= now))
            .Where(p => !exhausted.Contains(p.Submission!.Assignment!.Classroom!.TeacherId))
            .OrderBy(p => p.Id).FirstOrDefaultAsync(ct);
        if (page is null) return null;

        // Two applications overlap while the host restarts one: only the one that changes the row gets the page.
        var (attempts, lostAt) = (page.ReadingAttempts, now + LostAfter);
        var taken = await db.SubmissionPages.Where(p => p.Id == page.Id && p.ReadingStatus == ReadingStatus.Pending && p.ReadingAttempts == attempts)
            .ExecuteUpdateAsync(set => set.SetProperty(p => p.ReadingAttempts, attempts + 1).SetProperty(p => p.ReadAfterUtc, lostAt), ct);
        if (taken == 0) return null;
        await db.Entry(page).ReloadAsync(ct);
        return page;
    }

    private async Task<PageContent> ReadAsync(SubmissionPage page, CancellationToken ct)
    {
        var assignment = await db.Submissions.Where(s => s.Id == page.SubmissionId).Select(s => new { s.Assignment!.Kind, s.Assignment.Classroom!.TeacherId }).SingleAsync(ct);
        var reader = services.GetRequiredKeyedService<IAssignmentReader>(assignment.Kind);
        return await credits.SpendAsync(assignment.TeacherId, () => reader.ReadAsync(new(() => store.OpenRead(page.StorageKey), page.ContentType), ct), ct);
    }

    private Task SaveAsync(SubmissionPage page, PageContent content, CancellationToken ct) => db.InTransactionAsync(
        async () =>
        {
            if (await InProgress(page).ExecuteUpdateAsync(set => set.SetProperty(p => p.ReadingStatus, ReadingStatus.Done), ct) == 0)
            {
                logger.LogInformation("Page {PageId} was deleted, or its reading cancelled, while it was being read", page.Id);
                return;
            }

            var lines = ReadingText.Format(content.Lines);
            var zones = content.Zones is null ? null : ZoneText.Format(content.Zones);
            db.PageReadings.Add(new() { PageId = page.Id, Lines = lines, OriginalLines = lines, Zones = zones, FoundZones = zones });
            if (content.Name is not null) await IdentifyAsync(page.SubmissionId, content.Name, ct);
            await db.SaveChangesAsync(ct);
        },
        ct);

    /// <summary>
    /// Gives a copy sent without a pupil to the one whose name it carries, added to the class when nobody has a name like
    /// it. When the name is only close, or the pupil already has a copy, the teacher decides.
    /// </summary>
    private async Task IdentifyAsync(int submissionId, PupilName name, CancellationToken ct)
    {
        // Written first: a teacher who names the pupil at this very moment waits for the end, instead of being overruled.
        var waiting = await db.Submissions.Where(s => s.Id == submissionId && s.StudentId == null)
            .ExecuteUpdateAsync(set => set.SetProperty(s => s.ReadFirstName, name.FirstName).SetProperty(s => s.ReadLastName, name.LastName), ct);
        if (waiting == 0) return;
        var submission = await db.Submissions.Include(s => s.Assignment).SingleAsync(s => s.Id == submissionId, ct);
        var classroomId = submission.Assignment!.ClassroomId;
        var match = PupilMatch.Find(name, await db.Students.Where(s => s.ClassroomId == classroomId).ToListAsync(ct));
        if (match.Student is null)
        {
            submission.Student = new() { FirstName = name.FirstName, LastName = name.LastName, ClassroomId = classroomId };
        }
        else if (match.IsCertain && !await db.Submissions.AnyAsync(s => s.AssignmentId == submission.AssignmentId && s.StudentId == match.Student.Id, ct))
        {
            submission.StudentId = match.Student.Id;
        }
        else
        {
            return;
        }

        submission.ReadFirstName = submission.ReadLastName = null;
    }

    private Task<int> PostponeAsync(SubmissionPage page, CancellationToken ct)
    {
        if (page.ReadingAttempts > RetryDelays.Length) return FailAsync(page, ct);
        var next = clock.GetUtcNow().UtcDateTime + RetryDelays[page.ReadingAttempts - 1];
        return InProgress(page).ExecuteUpdateAsync(set => set.SetProperty(p => p.ReadAfterUtc, next), ct);
    }

    private Task<int> FailAsync(SubmissionPage page, CancellationToken ct) =>
        InProgress(page).ExecuteUpdateAsync(set => set.SetProperty(p => p.ReadingStatus, ReadingStatus.Failed), ct);

    /// <summary>The page, unless it was deleted, cancelled or asked again since this attempt took it.</summary>
    private IQueryable<SubmissionPage> InProgress(SubmissionPage page) =>
        db.SubmissionPages.Where(p => p.Id == page.Id && p.ReadingStatus == ReadingStatus.Pending && p.ReadingAttempts == page.ReadingAttempts);
}
