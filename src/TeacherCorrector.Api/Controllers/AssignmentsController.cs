using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TeacherCorrector.Api.Contracts;
using TeacherCorrector.Api.Demo;
using TeacherCorrector.Api.Services;

namespace TeacherCorrector.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/assignments")]
public sealed class AssignmentsController(AssignmentService assignments) : ControllerBase
{
    [HttpGet]
    public Task<List<AssignmentDto>> ListAsync(CancellationToken ct) => assignments.ListAsync(ct);

    [OpenToDemo]
    [HttpGet("{id:int}")]
    public Task<AssignmentDetailDto> GetAsync(int id, CancellationToken ct) => assignments.GetAsync(id, ct);

    [HttpPost]
    public async Task<IActionResult> CreateAsync(AssignmentRequest request, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, new { Id = await assignments.CreateAsync(request, ct) });

    [OpenToDemo]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateAsync(int id, AssignmentRequest request, CancellationToken ct)
    {
        await assignments.UpdateAsync(id, request, ct);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteAsync(int id, CancellationToken ct)
    {
        await assignments.DeleteAsync(id, ct);
        return NoContent();
    }
}
