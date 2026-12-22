using Microsoft.EntityFrameworkCore;
using TeacherCorrector.Api.Contracts;
using TeacherCorrector.Api.Data;
using TeacherCorrector.Api.Grading;

namespace TeacherCorrector.Api.Services;

/// <summary>Lets the teacher say whose copy it is, when the name was not recognized or was mistaken for another.</summary>
public sealed class CopyAttributionService(AppDbContext db, SchoolAccess access, GradingLock gradings)
{
    /// <returns>The pupil who now has the copy.</returns>
    public async Task<int> AssignAsync(int copyId, CopyStudentRequest request, CancellationToken ct)
    {
        var copy = await access.Submissions.Include(s => s.Assignment).SingleOrDefaultAsync(s => s.Id == copyId, ct) ?? throw SchoolException.NotFound();
        await gradings.CheckAsync(g => g.SubmissionId == copyId, ct);
        copy.Student = await FindOrAddStudentAsync(copy.Assignment!.ClassroomId, request, ct);
        copy.ReadFirstName = copy.ReadLastName = null;
        if (copy.Student.Id != 0 && await db.Submissions.AnyAsync(s => s.AssignmentId == copy.AssignmentId && s.StudentId == copy.Student.Id && s.Id != copyId, ct))
            throw SchoolException.Conflict("Cet élève a déjà une copie pour ce devoir.");
        await db.SaveChangesAsync(ct);
        return copy.Student.Id;
    }

    private async Task<Student> FindOrAddStudentAsync(int classroomId, CopyStudentRequest request, CancellationToken ct)
    {
        if (request.StudentId is { } id)
        {
            return await db.Students.SingleOrDefaultAsync(s => s.Id == id && s.ClassroomId == classroomId, ct)
                ?? throw SchoolException.Invalid("Cet élève n'est pas dans la classe de ce devoir.");
        }

        if (string.IsNullOrWhiteSpace(request.FirstName)) throw SchoolException.Invalid("Indiquez le prénom de l'élève.");
        return new() { FirstName = request.FirstName.Trim(), LastName = request.LastName?.Trim() ?? "", ClassroomId = classroomId };
    }
}
