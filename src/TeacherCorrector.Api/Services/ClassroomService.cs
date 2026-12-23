using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using TeacherCorrector.Api.Auth;
using TeacherCorrector.Api.Contracts;
using TeacherCorrector.Api.Data;

namespace TeacherCorrector.Api.Services;

public sealed class ClassroomService(AppDbContext db, SchoolAccess access, ICurrentUser current, SubmissionService submissions)
{
    public static readonly Expression<Func<Classroom, ClassroomDto>> ToDto = c =>
        new(c.Id, c.Name, c.Level, c.TeacherId, c.Teacher!.FirstName + " " + c.Teacher.LastName, c.Students.Count, c.Assignments.Count, c.IsExample);

    public Task<List<ClassroomDto>> ListAsync(CancellationToken ct) => access.Classrooms.OrderBy(c => c.Level).ThenBy(c => c.Name).Select(ToDto).ToListAsync(ct);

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
        var classroom = await access.OwnClassroomAsync(id, ct);
        classroom.TeacherId = await ChooseTeacherAsync(request.TeacherId, classroom.TeacherId, ct);
        classroom.Name = request.Name.Trim();
        classroom.Level = request.Level;
        await db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct)
    {
        var classroom = await access.OwnClassroomAsync(id, ct);
        if (await db.Students.AnyAsync(s => s.ClassroomId == id, ct) || await db.Assignments.AnyAsync(a => a.ClassroomId == id, ct))
            throw SchoolException.Conflict("Cette classe contient encore des élèves ou des devoirs. Supprimez-les d'abord.");
        db.Classrooms.Remove(classroom);
        await db.SaveChangesAsync(ct);
    }

    /// <summary>Removes classes with their pupils, assignments, copies and photos. The caller has already checked the access to them.</summary>
    public async Task DeleteWithContentAsync(IQueryable<Classroom> deleted, CancellationToken ct)
    {
        var classrooms = await deleted.Include(c => c.Students).Include(c => c.Assignments).AsSplitQuery().ToListAsync(ct);
        if (classrooms.Count == 0) return;
        var ids = classrooms.ConvertAll(c => c.Id);
        db.Students.RemoveRange(classrooms.SelectMany(c => c.Students));
        db.Assignments.RemoveRange(classrooms.SelectMany(c => c.Assignments));
        db.Classrooms.RemoveRange(classrooms);
        await submissions.SaveDeletionAsync(s => ids.Contains(s.Assignment!.ClassroomId), ct);
    }

    /// <summary>The requested teacher when the head of a school names one of its teachers, else <paramref name="fallbackId"/>.</summary>
    private async Task<string> ChooseTeacherAsync(string? requestedId, string fallbackId, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(requestedId) || requestedId == fallbackId || !await access.HeadedSchools.AnyAsync(ct)) return fallbackId;
        return await access.Teachers.AnyAsync(u => u.Id == requestedId, ct)
            ? requestedId
            : throw SchoolException.Invalid("Cette personne n'est pas un enseignant de votre école.");
    }
}
