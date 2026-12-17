using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TeacherCorrector.Api.Data;
using TeacherCorrector.Api.Grading;

namespace TeacherCorrector.Api.Services;

public sealed record PageImage(Stream Content, string ContentType);

/// <summary>Owns the copies: the rows in the database and the photographed pages in the store.</summary>
public sealed class SubmissionService(AppDbContext db, SchoolAccess access, GradingLock gradings, IPageStore store, IOptions<StorageOptions> options,
    TimeProvider clock)
{
    /// <param name="photo">A seekable stream: its type is read from its first bytes before it is stored.</param>
    public async Task<int> AddPageAsync(int assignmentId, int studentId, Stream photo, CancellationToken ct)
    {
        await CheckStudentAsync(assignmentId, studentId, ct);
        await gradings.CheckAsync(g => g.Submission!.AssignmentId == assignmentId && g.Submission.StudentId == studentId, ct);
        var contentType = await CheckPhotoAsync(photo, ct);
        var submission = await FindOrStartAsync(assignmentId, studentId, ct);
        var page = new SubmissionPage
        {
            Number = submission.Pages.Select(p => p.Number).DefaultIfEmpty(0).Max() + 1,
            StorageKey = await store.SaveAsync(photo, ct),
            ContentType = contentType
        };
        submission.Pages.Add(page);
        await SaveOrDiscardFileAsync(page.StorageKey, ct);
        return page.Id;
    }

    public async Task<PageImage> OpenPageAsync(int pageId, CancellationToken ct)
    {
        var page = await access.PageAsync(pageId, ct);
        return new(store.OpenRead(page.StorageKey), page.ContentType);
    }

    /// <summary>Removes a page, and the copy itself when it was its last page.</summary>
    public async Task DeletePageAsync(int pageId, CancellationToken ct)
    {
        var page = await access.PageAsync(pageId, ct);
        await gradings.RemoveAsync(g => g.SubmissionId == page.SubmissionId, ct);
        if (await db.SubmissionPages.AnyAsync(p => p.SubmissionId == page.SubmissionId && p.Id != pageId, ct))
        {
            db.SubmissionPages.Remove(page);
        }
        else
        {
            db.Submissions.Remove(await db.Submissions.SingleAsync(s => s.Id == page.SubmissionId, ct));
        }

        await db.SaveChangesAsync(ct);
        store.Delete(page.StorageKey);
    }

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

    private async Task CheckStudentAsync(int assignmentId, int studentId, CancellationToken ct)
    {
        var assignment = await access.AssignmentAsync(assignmentId, ct);
        if (!await db.Students.AnyAsync(s => s.Id == studentId && s.ClassroomId == assignment.ClassroomId, ct))
            throw SchoolException.Invalid("Cet élève n'est pas dans la classe de ce devoir.");
    }

    private async Task<string> CheckPhotoAsync(Stream photo, CancellationToken ct)
    {
        if (photo.Length == 0) throw SchoolException.Invalid("Cette photo est vide.");
        if (photo.Length > options.Value.MaxPageBytes)
            throw SchoolException.Invalid($"Cette photo dépasse {options.Value.MaxPageMegabytes} Mo.");
        return await ImageFormat.DetectAsync(photo, ct)
            ?? throw SchoolException.Invalid("Ce fichier n'est pas une photo JPEG, PNG ou WebP.");
    }

    private async Task<Submission> FindOrStartAsync(int assignmentId, int studentId, CancellationToken ct)
    {
        var existing = await db.Submissions.Include(s => s.Pages)
            .SingleOrDefaultAsync(s => s.AssignmentId == assignmentId && s.StudentId == studentId, ct);
        if (existing is not null) return existing;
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
