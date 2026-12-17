using Microsoft.EntityFrameworkCore;
using TeacherCorrector.Api.Auth;
using TeacherCorrector.Api.Contracts;
using TeacherCorrector.Api.Data;

namespace TeacherCorrector.Api.Services;

public sealed class ClassroomService(AppDbContext db, SchoolAccess access, ICurrentUser current)
{
    public Task<List<ClassroomDto>> ListAsync(CancellationToken ct) =>
        access.Classrooms.OrderBy(c => c.Level).ThenBy(c => c.Name)
            .Select(c => new ClassroomDto(c.Id, c.Name, c.Level, c.TeacherId, c.Teacher!.FirstName + " " + c.Teacher.LastName,
                c.Students.Count, c.Assignments.Count))
            .ToListAsync(ct);

    public async Task<int> CreateAsync(ClassroomRequest request, CancellationToken ct)
    {
        var teacherId = await ChooseTeacherAsync(request.TeacherId, current.Id, ct);
        var classroom = new Classroom { Name = request.Name.Trim(), Level = request.Level, TeacherId = teacherId };
        db.Classrooms.Add(classroom);
        await db.SaveChangesAsync(ct);
        return classroom.Id;
    }

    public async Task UpdateAsync(int id, ClassroomRequest request, CancellationToken ct)
    {
        var classroom = await access.ClassroomAsync(id, ct);
        classroom.TeacherId = await ChooseTeacherAsync(request.TeacherId, classroom.TeacherId, ct);
        classroom.Name = request.Name.Trim();
        classroom.Level = request.Level;
        await db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct)
    {
        var classroom = await access.ClassroomAsync(id, ct);
        if (await db.Students.AnyAsync(s => s.ClassroomId == id, ct) || await db.Assignments.AnyAsync(a => a.ClassroomId == id, ct))
            throw SchoolException.Conflict("Cette classe contient encore des élèves ou des devoirs. Supprimez-les d'abord.");
        db.Classrooms.Remove(classroom);
        await db.SaveChangesAsync(ct);
    }

    /// <summary>The requested teacher when an administrator names one, else <paramref name="fallbackId"/>.</summary>
    private async Task<string> ChooseTeacherAsync(string? requestedId, string fallbackId, CancellationToken ct)
    {
        if (!current.IsAdministrator || string.IsNullOrEmpty(requestedId)) return fallbackId;
        return await db.Users.AnyAsync(u => u.Id == requestedId, ct)
            ? requestedId
            : throw SchoolException.Invalid("Cet enseignant n'existe plus.");
    }
}
