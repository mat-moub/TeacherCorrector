using Microsoft.EntityFrameworkCore;
using TeacherCorrector.Api.Contracts;
using TeacherCorrector.Api.Data;
using TeacherCorrector.Api.Grading;
using TeacherCorrector.Api.Services;

namespace TeacherCorrector.Api.Reading;

/// <summary>What a teacher can do with the readings: look at one, correct it, stop one, and ask for a failed one again.</summary>
public sealed class PageReadingService(AppDbContext db, SchoolAccess access, GradingLock gradings)
{
    public async Task<PageReadingDto> GetAsync(int pageId, CancellationToken ct)
    {
        var page = await access.PageAsync(pageId, ct);
        var reading = await db.PageReadings.AsNoTracking().SingleOrDefaultAsync(r => r.PageId == pageId, ct);
        if (reading is null) return new(page.ReadingStatus, [], null, null, null);
        var isMaths = await access.Submissions.AnyAsync(s => s.Id == page.SubmissionId && s.Assignment!.Kind == AssignmentKind.Maths, ct);
        return new(page.ReadingStatus, ReadingText.Parse(reading.Lines), reading.OriginalLines is { } original ? ReadingText.Parse(original) : null,
            isMaths ? PageZoneService.Known(reading.Zones) : null, reading.FoundZones is { } found ? ZoneText.Parse(found) : null);
    }

    /// <summary>Keeps the teacher's corrections. A page is approved only once every doubt is settled.</summary>
    public async Task SaveAsync(int pageId, PageReadingRequest request, CancellationToken ct)
    {
        var page = await access.PageAsync(pageId, ct);
        if (page.ReadingStatus is not (ReadingStatus.Done or ReadingStatus.Checked)) throw SchoolException.Conflict("Cette page n'a pas encore été lue.");
        if (request.IsChecked && request.Lines.Any(l => l.Any(w => w.IsDoubtful && !w.IsSetAside))) throw SchoolException.Invalid("Il reste des mots à vérifier sur cette page.");

        var lines = ReadingText.Format(request.Lines.Where(l => l.Count > 0).Select(l => l.Select(w => w.ToWord())));
        var reading = await db.PageReadings.SingleAsync(r => r.PageId == pageId, ct);
        // The grading compares another text. Approving the same one changes nothing: a copy of maths can be graded before.
        if (reading.Lines != lines) await gradings.RemoveAsync(g => g.SubmissionId == page.SubmissionId, ct);
        reading.Lines = lines;
        page.ReadingStatus = request.IsChecked ? ReadingStatus.Checked : ReadingStatus.Done;
        await db.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Stops waiting for the pages of a copy that are not read yet: they count as not read, and can be asked again. A call
    /// already sent goes to its end, but <see cref="PageReadingQueue"/> throws its answer away.
    /// </summary>
    public async Task CancelAsync(int copyId, CancellationToken ct)
    {
        if (!await access.Submissions.AnyAsync(s => s.Id == copyId, ct)) throw SchoolException.NotFound();
        await access.Pages.Where(p => p.SubmissionId == copyId && p.ReadingStatus == ReadingStatus.Pending)
            .ExecuteUpdateAsync(set => set.SetProperty(p => p.ReadingStatus, ReadingStatus.Failed), ct);
    }

    public async Task RetryAsync(int assignmentId, int studentId, CancellationToken ct)
    {
        await access.AssignmentAsync(assignmentId, ct);
        await AskAgainAsync(
            access.Pages.Where(p => p.Submission!.AssignmentId == assignmentId && p.Submission.StudentId == studentId && p.ReadingStatus == ReadingStatus.Failed),
            ct);
    }

    /// <summary>
    /// Forgets what was read on every page of an assignment, with the teacher's corrections, and reads it all again. A page
    /// being read at this moment starts over too. The caller saves it together with the change that asks for it.
    /// </summary>
    public async Task RestartAsync(int assignmentId, CancellationToken ct)
    {
        var pages = access.Pages.Where(p => p.Submission!.AssignmentId == assignmentId);
        await db.PageReadings.Where(r => pages.Any(p => p.Id == r.PageId)).ExecuteDeleteAsync(ct);
        await AskAgainAsync(pages, ct);
    }

    private static Task<int> AskAgainAsync(IQueryable<SubmissionPage> pages, CancellationToken ct) =>
        pages.ExecuteUpdateAsync(set => set.SetProperty(p => p.ReadingStatus, ReadingStatus.Pending)
            .SetProperty(p => p.ReadingAttempts, 0).SetProperty(p => p.ReadAfterUtc, (DateTime?)null), ct);
}
