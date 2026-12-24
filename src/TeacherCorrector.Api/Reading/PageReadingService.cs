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
        return new(page.ReadingStatus, reading is null ? [] : ReadingText.Parse(reading.Lines), reading?.OriginalLines is { } original ? ReadingText.Parse(original) : null);
    }

    /// <summary>Keeps the teacher's corrections. A page is approved only once every doubt is settled.</summary>
    public async Task SaveAsync(int pageId, PageReadingRequest request, CancellationToken ct)
    {
        var page = await access.PageAsync(pageId, ct);
        if (page.ReadingStatus is not (ReadingStatus.Done or ReadingStatus.Checked)) throw SchoolException.Conflict("Cette page n'a pas encore été lue.");
        if (request.IsChecked && request.Lines.Any(l => l.Any(w => w.IsDoubtful && !w.IsSetAside))) throw SchoolException.Invalid("Il reste des mots à vérifier sur cette page.");

        var lines = ReadingText.Format(request.Lines.Where(l => l.Count > 0).Select(l => l.Select(w => new ReadWord(w.Text, w.Alternative, w.IsDoubtful, w.IsSetAside, w.Place?.ToPlace(), w.WasDoubtful))));
        var reading = await db.PageReadings.SingleAsync(r => r.PageId == pageId, ct);
        // The grading compares another text, or lacks this page.
        if (reading.Lines != lines || page.ReadingStatus != ReadingStatus.Checked)
            await gradings.RemoveAsync(g => g.SubmissionId == page.SubmissionId, ct);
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
        await access.Pages
            .Where(p => p.Submission!.AssignmentId == assignmentId && p.Submission.StudentId == studentId && p.ReadingStatus == ReadingStatus.Failed)
            .ExecuteUpdateAsync(set => set.SetProperty(p => p.ReadingStatus, ReadingStatus.Pending)
                .SetProperty(p => p.ReadingAttempts, 0).SetProperty(p => p.ReadAfterUtc, (DateTime?)null), ct);
    }
}
