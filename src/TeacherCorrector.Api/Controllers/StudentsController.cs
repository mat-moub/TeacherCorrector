using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TeacherCorrector.Api.Contracts;
using TeacherCorrector.Api.Services;

namespace TeacherCorrector.Api.Controllers;

[ApiController]
[Authorize]
[Route("api")]
public sealed class StudentsController(StudentService students) : ControllerBase
{
    [HttpGet("students")]
    public Task<List<StudentDto>> ListAsync(int? classroomId, CancellationToken ct) => students.ListAsync(classroomId, ct);

    [HttpPost("classrooms/{classroomId:int}/students")]
    public async Task<IActionResult> AddAsync(int classroomId, List<StudentRequest> requests, CancellationToken ct)
    {
        await students.AddAsync(classroomId, requests, ct);
        return StatusCode(StatusCodes.Status201Created);
    }

    [HttpPut("students/{id:int}")]
    public async Task<IActionResult> UpdateAsync(int id, StudentRequest request, CancellationToken ct)
    {
        await students.UpdateAsync(id, request, ct);
        return NoContent();
    }

    [HttpDelete("students/{id:int}")]
    public async Task<IActionResult> DeleteAsync(int id, CancellationToken ct)
    {
        await students.DeleteAsync(id, ct);
        return NoContent();
    }
}
