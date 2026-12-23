using Microsoft.EntityFrameworkCore;
using TeacherCorrector.Api.Contracts;
using TeacherCorrector.Api.Data;

namespace TeacherCorrector.Api.Services;

public sealed class StudentService(AppDbContext db, SchoolAccess access, SubmissionService submissions)
{
    private const int MaxStudentsAtOnce = 100;

    public Task<List<StudentDto>> ListAsync(int? classroomId, CancellationToken ct) =>
        access.Students.Where(s => classroomId == null || s.ClassroomId == classroomId)
            .OrderBy(s => s.LastName).ThenBy(s => s.FirstName).ThenBy(s => s.Id)
            .Select(s => new StudentDto(s.Id, s.FirstName, s.LastName, s.ClassroomId, s.Classroom!.Name)).ToListAsync(ct);

    /// <summary>Adds one student or a whole class list.</summary>
    public async Task AddAsync(int classroomId, IReadOnlyCollection<StudentRequest> requests, CancellationToken ct)
    {
        var classroom = await access.OwnClassroomAsync(classroomId, ct);
        if (requests.Count is 0 or > MaxStudentsAtOnce) throw SchoolException.Invalid($"Ajoutez entre 1 et {MaxStudentsAtOnce} élèves à la fois.");
        db.Students.AddRange(requests.Select(s => new Student { FirstName = s.FirstName.Trim(), LastName = s.LastName.Trim(), ClassroomId = classroom.Id }));
        await db.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(int id, StudentRequest request, CancellationToken ct)
    {
        var student = await access.StudentAsync(id, ct);
        student.FirstName = request.FirstName.Trim();
        student.LastName = request.LastName.Trim();
        await db.SaveChangesAsync(ct);
    }

    /// <summary>Removes the student with their copies and photos.</summary>
    public async Task DeleteAsync(int id, CancellationToken ct)
    {
        var student = await access.StudentAsync(id, ct);
        db.Students.Remove(student);
        await submissions.SaveDeletionAsync(s => s.StudentId == id, ct);
    }
}
