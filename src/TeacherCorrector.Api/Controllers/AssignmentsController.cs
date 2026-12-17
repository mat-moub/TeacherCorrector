using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TeacherCorrector.Api.Data;
using TeacherCorrector.Api.Services;

namespace TeacherCorrector.Api.Controllers;

/// <param name="Received">Students whose copy has arrived.</param>
public sealed record AssignmentDto(int Id, string Title, AssignmentKind Kind, DateOnly GivenOn, int MaxScore, int ClassroomId, string ClassroomName,
    int Students, int Received);
public sealed record CopyDto(int StudentId, string FirstName, string LastName, SubmissionStatus? Status, IReadOnlyList<int> PageIds);
public sealed record AssignmentDetailDto(AssignmentDto Assignment, string ReferenceText, IReadOnlyList<CopyDto> Copies);

/// <param name="ClassroomId">Set at creation; a later change is ignored, since the copies belong to that class.</param>
public sealed record AssignmentRequest([Required, StringLength(200)] string Title, AssignmentKind Kind, DateOnly GivenOn,
    [StringLength(20000)] string? ReferenceText, [Range(1, 100)] int MaxScore, int ClassroomId);

[ApiController]
[Authorize]
[Route("api")]
public sealed class AssignmentsController(AppDbContext db, SchoolAccess access, SubmissionService submissions, IPageStore store) : ControllerBase
{
    [HttpGet("assignments")]
    public Task<List<AssignmentDto>> ListAsync(CancellationToken ct) =>
        Summaries(access.Assignments.OrderByDescending(a => a.GivenOn).ThenByDescending(a => a.Id)).ToListAsync(ct);

    [HttpGet("assignments/{id:int}")]
    public async Task<AssignmentDetailDto> GetAsync(int id, CancellationToken ct)
    {
        var assignment = await access.AssignmentAsync(id, ct);
        var summary = await Summaries(db.Assignments.Where(a => a.Id == id)).SingleAsync(ct);
        var students = await db.Students.Where(s => s.ClassroomId == assignment.ClassroomId)
            .OrderBy(s => s.LastName).ThenBy(s => s.FirstName).ThenBy(s => s.Id).ToListAsync(ct);
        var copies = await db.Submissions.Include(s => s.Pages).Where(s => s.AssignmentId == id).ToDictionaryAsync(s => s.StudentId, ct);
        return new(summary, assignment.ReferenceText, [.. students.Select(s =>
        {
            var copy = copies.GetValueOrDefault(s.Id);
            return new CopyDto(s.Id, s.FirstName, s.LastName, copy?.Status, [.. copy?.Pages.OrderBy(p => p.Number).Select(p => p.Id) ?? []]);
        })]);
    }

    [HttpPost("assignments")]
    public async Task<IActionResult> CreateAsync(AssignmentRequest request, CancellationToken ct)
    {
        var classroom = await access.ClassroomAsync(request.ClassroomId, ct);
        var assignment = new Assignment { Title = request.Title.Trim(), ClassroomId = classroom.Id };
        Apply(assignment, request);
        db.Assignments.Add(assignment);
        await db.SaveChangesAsync(ct);
        return StatusCode(StatusCodes.Status201Created, new { assignment.Id });
    }

    [HttpPut("assignments/{id:int}")]
    public async Task<IActionResult> UpdateAsync(int id, AssignmentRequest request, CancellationToken ct)
    {
        Apply(await access.AssignmentAsync(id, ct), request);
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpDelete("assignments/{id:int}")]
    public async Task<IActionResult> DeleteAsync(int id, CancellationToken ct)
    {
        await submissions.DeleteAssignmentAsync(id, ct);
        return NoContent();
    }

    /// <summary>One photo per request, so that a failed one is sent again alone.</summary>
    [HttpPost("assignments/{id:int}/students/{studentId:int}/pages")]
    [RequestSizeLimit(30 * 1024 * 1024)]
    public async Task<IActionResult> AddPageAsync(int id, int studentId, IFormFile file, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, new { Id = await submissions.AddPageAsync(id, studentId, file, ct) });

    [HttpGet("pages/{id:int}/image")]
    public async Task<IActionResult> ImageAsync(int id, CancellationToken ct)
    {
        var page = await access.Pages.SingleOrDefaultAsync(p => p.Id == id, ct) ?? throw SchoolException.NotFound();
        Response.Headers.CacheControl = "private, no-store";
        Response.Headers.XContentTypeOptions = "nosniff";
        return File(store.OpenRead(page.StorageKey), page.ContentType);
    }

    [HttpDelete("pages/{id:int}")]
    public async Task<IActionResult> DeletePageAsync(int id, CancellationToken ct)
    {
        await submissions.DeletePageAsync(id, ct);
        return NoContent();
    }

    private static void Apply(Assignment assignment, AssignmentRequest request) =>
        (assignment.Title, assignment.Kind, assignment.GivenOn, assignment.ReferenceText, assignment.MaxScore) =
        (request.Title.Trim(), request.Kind, request.GivenOn, request.ReferenceText?.Trim() ?? string.Empty, request.MaxScore);

    private static IQueryable<AssignmentDto> Summaries(IQueryable<Assignment> assignments) =>
        assignments.Select(a => new AssignmentDto(a.Id, a.Title, a.Kind, a.GivenOn, a.MaxScore, a.ClassroomId, a.Classroom!.Name,
            a.Classroom.Students.Count, a.Submissions.Count));
}
