using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TeacherCorrector.Api.Data;
using TeacherCorrector.Api.Services;

namespace TeacherCorrector.Api.Controllers;

public sealed record ClassroomDto(int Id, string Name, SchoolLevel Level, string TeacherId, string TeacherName, int Students, int Assignments);

/// <param name="TeacherId">Only an administrator chooses it; a teacher's classes are their own.</param>
public sealed record ClassroomRequest([Required, StringLength(100)] string Name, SchoolLevel Level, string? TeacherId);
public sealed record StudentDto(int Id, string FirstName, string LastName, int ClassroomId, string ClassroomName);
public sealed record StudentRequest([Required, StringLength(100)] string FirstName, [Required, StringLength(100)] string LastName);

[ApiController]
[Authorize]
[Route("api")]
public sealed class ClassroomsController(AppDbContext db, SchoolAccess access, SubmissionService submissions) : ControllerBase
{
    private const int MaxStudentsAtOnce = 100;

    [HttpGet("classrooms")]
    public Task<List<ClassroomDto>> ListAsync(CancellationToken ct) =>
        access.Classrooms.OrderBy(c => c.Level).ThenBy(c => c.Name)
            .Select(c => new ClassroomDto(c.Id, c.Name, c.Level, c.TeacherId, c.Teacher!.FirstName + " " + c.Teacher.LastName,
                c.Students.Count, c.Assignments.Count))
            .ToListAsync(ct);

    [HttpPost("classrooms")]
    public async Task<IActionResult> CreateAsync(ClassroomRequest request, CancellationToken ct)
    {
        var classroom = new Classroom { Name = request.Name.Trim(), Level = request.Level, TeacherId = await TeacherAsync(request, access.UserId, ct) };
        db.Classrooms.Add(classroom);
        await db.SaveChangesAsync(ct);
        return StatusCode(StatusCodes.Status201Created, new { classroom.Id });
    }

    [HttpPut("classrooms/{id:int}")]
    public async Task<IActionResult> UpdateAsync(int id, ClassroomRequest request, CancellationToken ct)
    {
        var classroom = await access.ClassroomAsync(id, ct);
        (classroom.Name, classroom.Level, classroom.TeacherId) = (request.Name.Trim(), request.Level, await TeacherAsync(request, classroom.TeacherId, ct));
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpDelete("classrooms/{id:int}")]
    public async Task<IActionResult> DeleteAsync(int id, CancellationToken ct)
    {
        var classroom = await access.ClassroomAsync(id, ct);
        if (await db.Students.AnyAsync(s => s.ClassroomId == id, ct) || await db.Assignments.AnyAsync(a => a.ClassroomId == id, ct))
            throw SchoolException.Conflict("Cette classe contient encore des élèves ou des devoirs. Supprimez-les d'abord.");
        db.Classrooms.Remove(classroom);
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpGet("students")]
    public Task<List<StudentDto>> StudentsAsync(int? classroomId, CancellationToken ct) =>
        access.Students.Where(s => classroomId == null || s.ClassroomId == classroomId)
            .OrderBy(s => s.LastName).ThenBy(s => s.FirstName).ThenBy(s => s.Id)
            .Select(s => new StudentDto(s.Id, s.FirstName, s.LastName, s.ClassroomId, s.Classroom!.Name)).ToListAsync(ct);

    /// <summary>Adds one student or a whole class list.</summary>
    [HttpPost("classrooms/{id:int}/students")]
    public async Task<IActionResult> AddStudentsAsync(int id, List<StudentRequest> request, CancellationToken ct)
    {
        var classroom = await access.ClassroomAsync(id, ct);
        if (request.Count is 0 or > MaxStudentsAtOnce) throw SchoolException.Invalid($"Ajoutez entre 1 et {MaxStudentsAtOnce} élèves à la fois.");
        db.Students.AddRange(request.Select(s => new Student { FirstName = s.FirstName.Trim(), LastName = s.LastName.Trim(), ClassroomId = classroom.Id }));
        await db.SaveChangesAsync(ct);
        return StatusCode(StatusCodes.Status201Created);
    }

    [HttpPut("students/{id:int}")]
    public async Task<IActionResult> UpdateStudentAsync(int id, StudentRequest request, CancellationToken ct)
    {
        var student = await access.StudentAsync(id, ct);
        (student.FirstName, student.LastName) = (request.FirstName.Trim(), request.LastName.Trim());
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpDelete("students/{id:int}")]
    public async Task<IActionResult> DeleteStudentAsync(int id, CancellationToken ct)
    {
        await submissions.DeleteStudentAsync(id, ct);
        return NoContent();
    }

    private async Task<string> TeacherAsync(ClassroomRequest request, string current, CancellationToken ct)
    {
        if (!access.IsAdministrator || string.IsNullOrEmpty(request.TeacherId)) return current;
        return await db.Users.AnyAsync(u => u.Id == request.TeacherId, ct)
            ? request.TeacherId
            : throw SchoolException.Invalid("Cet enseignant n'existe plus.");
    }
}
