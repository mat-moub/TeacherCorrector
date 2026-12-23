using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TeacherCorrector.Api.Contracts;
using TeacherCorrector.Api.Credits;
using TeacherCorrector.Api.Data;
using TeacherCorrector.Api.Services;

namespace TeacherCorrector.Api.Controllers;

[ApiController]
[Authorize(Roles = Roles.Administrator)]
[Route("api/teachers")]
public sealed class TeachersController(TeacherService teachers, CreditService credits) : ControllerBase
{
    [HttpGet]
    public Task<List<TeacherDto>> ListAsync(CancellationToken ct) => teachers.ListAsync(ct);

    [HttpPost]
    public async Task<IActionResult> CreateAsync(TeacherRequest request, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, new { Id = await teachers.CreateAsync(request, ct) });

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateAsync(string id, TeacherRequest request, CancellationToken ct)
    {
        await teachers.UpdateAsync(id, request, ct);
        return NoContent();
    }

    [HttpPost("{id}/credits")]
    public async Task<IActionResult> GrantCreditsAsync(string id, CreditGrantRequest request, CancellationToken ct)
    {
        await credits.GrantAsync(id, request.Credits, ct);
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteAsync(string id, CancellationToken ct)
    {
        await teachers.DeleteAsync(id, ct);
        return NoContent();
    }
}
