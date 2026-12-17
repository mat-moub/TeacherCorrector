using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TeacherCorrector.Api.Data;

namespace TeacherCorrector.Api.Services;

/// <summary>Receives the photographed pages and files them under a student's copy.</summary>
public sealed class SubmissionService(AppDbContext db, SchoolAccess access, IPageStore store, IOptions<StorageOptions> options, TimeProvider clock)
{
    public async Task<int> AddPageAsync(int assignmentId, int studentId, IFormFile file, CancellationToken ct)
    {
        var assignment = await access.AssignmentAsync(assignmentId, ct);
        if (!await db.Students.AnyAsync(s => s.Id == studentId && s.ClassroomId == assignment.ClassroomId, ct))
            throw SchoolException.Invalid("Cet élève n'est pas dans la classe de ce devoir.");
        if (file.Length == 0) throw SchoolException.Invalid("Cette photo est vide.");
        if (file.Length > options.Value.MaxPageBytes)
            throw SchoolException.Invalid($"Cette photo dépasse {options.Value.MaxPageMegabytes} Mo.");

        await using var content = file.OpenReadStream();
        var header = new byte[12];
        var read = await content.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false, ct);
        var contentType = ImageFormat.Detect(header.AsSpan(0, read))
            ?? throw SchoolException.Invalid("Ce fichier n'est pas une photo JPEG, PNG ou WebP.");
        content.Position = 0;

        var submission = await db.Submissions.Include(s => s.Pages)
            .SingleOrDefaultAsync(s => s.AssignmentId == assignmentId && s.StudentId == studentId, ct);
        if (submission is null)
        {
            submission = new Submission { AssignmentId = assignmentId, StudentId = studentId, CreatedUtc = clock.GetUtcNow().UtcDateTime };
            db.Submissions.Add(submission);
        }

        var key = await store.SaveAsync(content, ct);
        var page = new SubmissionPage
        {
            Number = submission.Pages.Select(p => p.Number).DefaultIfEmpty(0).Max() + 1,
            StorageKey = key,
            ContentType = contentType
        };
        submission.Pages.Add(page);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            store.Delete(key);
            if (ex is DbUpdateException) throw SchoolException.Conflict("Cette photo n'a pas pu être enregistrée. Renvoyez-la.");
            throw;
        }

        return page.Id;
    }

    /// <summary>Removes a page, and the copy itself when it was its last page.</summary>
    public async Task DeletePageAsync(int pageId, CancellationToken ct)
    {
        var page = await access.Pages.Include(p => p.Submission).SingleOrDefaultAsync(p => p.Id == pageId, ct)
            ?? throw SchoolException.NotFound();
        if (await db.SubmissionPages.AnyAsync(p => p.SubmissionId == page.SubmissionId && p.Id != pageId, ct)) db.SubmissionPages.Remove(page);
        else db.Submissions.Remove(page.Submission!);
        await db.SaveChangesAsync(ct);
        store.Delete(page.StorageKey);
    }

    public async Task DeleteStudentAsync(int id, CancellationToken ct)
    {
        var student = await access.StudentAsync(id, ct);
        var keys = await db.SubmissionPages.Where(p => p.Submission!.StudentId == id).Select(p => p.StorageKey).ToListAsync(ct);
        db.Students.Remove(student);
        await SaveAndDeleteFilesAsync(keys, ct);
    }

    public async Task DeleteAssignmentAsync(int id, CancellationToken ct)
    {
        var assignment = await access.AssignmentAsync(id, ct);
        var keys = await db.SubmissionPages.Where(p => p.Submission!.AssignmentId == id).Select(p => p.StorageKey).ToListAsync(ct);
        db.Assignments.Remove(assignment);
        await SaveAndDeleteFilesAsync(keys, ct);
    }

    // Rows first: a file left behind is harmless, a row without its file is a broken copy.
    private async Task SaveAndDeleteFilesAsync(List<string> keys, CancellationToken ct)
    {
        await db.SaveChangesAsync(ct);
        foreach (var key in keys) store.Delete(key);
    }
}
