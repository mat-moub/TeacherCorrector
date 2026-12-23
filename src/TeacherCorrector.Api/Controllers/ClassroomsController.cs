using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TeacherCorrector.Api.Contracts;
using TeacherCorrector.Api.Grading;
using TeacherCorrector.Api.Services;

namespace TeacherCorrector.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/classrooms")]
public sealed class ClassroomsController(ClassroomService classrooms, ClassResultService results) : ControllerBase
{
    [HttpGet]
    public Task<List<ClassroomDto>> ListAsync(CancellationToken ct) => classrooms.ListAsync(ct);

    /// <summary>The class, its pupils and what their approved scores say.</summary>
    [HttpGet("{id:int}/dashboard")]
    public Task<ClassDashboardDto> DashboardAsync(int id, CancellationToken ct) => results.DashboardAsync(id, ct);

    [HttpPost]
    public async Task<IActionResult> CreateAsync(ClassroomRequest request, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, new { Id = await classrooms.CreateAsync(request, ct) });

    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateAsync(int id, ClassroomRequest request, CancellationToken ct)
    {
        await classrooms.UpdateAsync(id, request, ct);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteAsync(int id, CancellationToken ct)
    {
        await classrooms.DeleteAsync(id, ct);
        return NoContent();
    }
}
