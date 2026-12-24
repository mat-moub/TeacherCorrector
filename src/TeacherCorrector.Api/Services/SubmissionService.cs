using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using TeacherCorrector.Api.Auth;
using TeacherCorrector.Api.Data;
using TeacherCorrector.Api.Demo;
using TeacherCorrector.Api.Grading;

namespace TeacherCorrector.Api.Services;

public sealed record PageImage(Stream Content, string ContentType);

/// <summary>Owns the copies: the rows in the database and the photographed pages in the store.</summary>
public sealed class SubmissionService(AppDbContext db, SchoolAccess access, GradingLock gradings, IPageStore store, PhotoCheck photos, DemoQuota demo,
    ICurrentUser current, TimeProvider clock)
{
    /// <param name="photo">A seekable stream: its type is read from its first bytes before it is stored.</param>
    public async Task<int> AddPageAsync(int assignmentId, int studentId, Stream photo, CancellationToken ct)
    {
        await CheckStudentAsync(assignmentId, studentId, ct);
        await gradings.CheckAsync(g => g.Submission!.AssignmentId == assignmentId && g.Submission.StudentId == studentId, ct);
        var contentType = await photos.CheckAsync(photo, ct);
        await demo.TakePhotoAsync(current.Id, ct);
        return (await StorePageAsync(await FindOrStartAsync(assignmentId, studentId, ct), photo, contentType, ct)).Id;
    }

    /// <summary>Adds a page whose pupil will be recognized by the name on it.</summary>
    /// <param name="copyId">The copy started by a previous page. Null for the first one.</param>
    /// <param name="photo">A seekable stream, as above.</param>
    public async Task<(int PageId, int CopyId)> AddUnassignedPageAsync(int assignmentId, int? copyId, Stream photo, CancellationToken ct)
    {
        await FindAssignmentAsync(assignmentId, ct);
        var submission = copyId is null
            ? Start(assignmentId, null)
            : await access.Submissions.Include(s => s.Pages).SingleOrDefaultAsync(s => s.Id == copyId && s.AssignmentId == assignmentId, ct) ?? throw SchoolException.NotFound();
        await gradings.CheckAsync(g => g.SubmissionId == copyId, ct);
        var page = await StorePageAsync(submission, photo, await photos.CheckAsync(photo, ct), ct);
        return (page.Id, page.SubmissionId);
    }

    public async Task<PageImage> OpenPageAsync(int pageId, CancellationToken ct)
    {
        var page = await access.PageAsync(pageId, ct);
        return new(store.OpenRead(page.StorageKey), page.ContentType);
    }

    /// <summary>
    /// Puts another photo in the place of a page, to be read from the start. It is a new page: a reading of the former photo
    /// still under way cannot be taken for its own.
    /// </summary>
    /// <param name="photo">A seekable stream, as above.</param>
    /// <returns>The new page.</returns>
    public async Task<int> ReplacePageAsync(int pageId, Stream photo, CancellationToken ct)
    {
        var former = await access.PageAsync(pageId, ct);
        var copy = await access.Submissions.Include(s => s.Pages).SingleAsync(s => s.Id == former.SubmissionId, ct);
        await FindAssignmentAsync(copy.AssignmentId, ct);
        await gradings.RemoveAsync(g => g.SubmissionId == copy.Id, ct);
        var contentType = await photos.CheckAsync(photo, ct);

        // The name came from the photo that leaves.
        if (copy.Pages.Count == 1) copy.ReadFirstName = copy.ReadLastName = null;
        var page = new SubmissionPage { SubmissionId = copy.Id, Number = former.Number, StorageKey = await store.SaveAsync(photo, ct), ContentType = contentType };
        db.SubmissionPages.Remove(former);
        db.SubmissionPages.Add(page);
        await SaveOrDiscardFileAsync(page.StorageKey, ct);
        store.Delete(former.StorageKey);
        return page.Id;
    }

    /// <summary>Removes a page, and the copy itself when it was its last page.</summary>
    public async Task DeletePageAsync(int pageId, CancellationToken ct)
    {
        var page = await access.PageAsync(pageId, ct);
        await DeletePagesAsync(page.SubmissionId, p => p.Id == pageId, ct);
    }

    /// <summary>Removes a copy with all its pages. Its pupil stays, and can be given another one.</summary>
    public Task DeleteCopyAsync(int copyId, CancellationToken ct) => DeletePagesAsync(copyId, _ => true, ct);

    /// <summary>
    /// Saves a pending deletion that takes copies with it, then deletes their photos. Rows go first: a file left
    /// behind is harmless, a row without its file is a broken copy.
    /// </summary>
    /// <param name="deleted">Which copies the deletion removes. The caller has already checked the access to them.</param>
    public async Task SaveDeletionAsync(Expression<Func<Submission, bool>> deleted, CancellationToken ct)
    {
        var keys = await db.Submissions.Where(deleted).SelectMany(s => s.Pages).Select(p => p.StorageKey).ToListAsync(ct);
        await db.SaveChangesAsync(ct);
        foreach (var key in keys) store.Delete(key);
    }

    private async Task DeletePagesAsync(int copyId, Predicate<SubmissionPage> isDeleted, CancellationToken ct)
    {
        List<SubmissionPage> deleted = [];
        await db.InTransactionAsync(
            async () =>
            {
                var copy = await access.Submissions.Include(s => s.Pages).SingleOrDefaultAsync(s => s.Id == copyId, ct) ?? throw SchoolException.NotFound();
                await gradings.RemoveAsync(g => g.SubmissionId == copyId, ct);
                deleted = copy.Pages.FindAll(isDeleted);
                if (deleted.Count == copy.Pages.Count) db.Submissions.Remove(copy);
                else db.SubmissionPages.RemoveRange(deleted);
                await db.SaveChangesAsync(ct);
                await demo.ReturnPhotosAsync(current.Id, deleted.Count, ct);
            },
            ct);
        foreach (var page in deleted) store.Delete(page.StorageKey);
    }

    /// <summary>An assignment that can receive copies: the example has its own.</summary>
    private async Task<Assignment> FindAssignmentAsync(int id, CancellationToken ct)
    {
        var assignment = await access.AssignmentAsync(id, ct);
        await access.OwnClassroomAsync(assignment.ClassroomId, ct);
        return assignment;
    }

    private async Task CheckStudentAsync(int assignmentId, int studentId, CancellationToken ct)
    {
        var assignment = await FindAssignmentAsync(assignmentId, ct);
        if (!await db.Students.AnyAsync(s => s.Id == studentId && s.ClassroomId == assignment.ClassroomId, ct))
            throw SchoolException.Invalid("Cet élève n'est pas dans la classe de ce devoir.");
    }

    private async Task<SubmissionPage> StorePageAsync(Submission submission, Stream photo, string contentType, CancellationToken ct)
    {
        var page = new SubmissionPage
        {
            Number = submission.Pages.Select(p => p.Number).DefaultIfEmpty(0).Max() + 1,
            StorageKey = await store.SaveAsync(photo, ct),
            ContentType = contentType
        };
        submission.Pages.Add(page);
        await SaveOrDiscardFileAsync(page.StorageKey, ct);
        return page;
    }

    private async Task<Submission> FindOrStartAsync(int assignmentId, int studentId, CancellationToken ct)
    {
        var existing = await db.Submissions.Include(s => s.Pages)
            .SingleOrDefaultAsync(s => s.AssignmentId == assignmentId && s.StudentId == studentId, ct);
        return existing ?? Start(assignmentId, studentId);
    }

    private Submission Start(int assignmentId, int? studentId)
    {
        var started = new Submission { AssignmentId = assignmentId, StudentId = studentId, CreatedUtc = clock.GetUtcNow().UtcDateTime };
        db.Submissions.Add(started);
        return started;
    }

    private async Task SaveOrDiscardFileAsync(string key, CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // Two pages of one copy sent at the same moment took the same number.
            store.Delete(key);
            throw SchoolException.Conflict("Cette photo n'a pas pu être enregistrée. Renvoyez-la.");
        }
        catch
        {
            store.Delete(key);
            throw;
        }
    }
}
