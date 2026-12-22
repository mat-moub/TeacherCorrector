using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TeacherCorrector.Api.Contracts;
using TeacherCorrector.Api.Services;

namespace TeacherCorrector.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/copies")]
public sealed class CopiesController(CopyAttributionService attributions) : ControllerBase
{
    [HttpPut("{id:int}/student")]
    public async Task<IActionResult> AssignAsync(int id, CopyStudentRequest request, CancellationToken ct) =>
        Ok(new { StudentId = await attributions.AssignAsync(id, request, ct) });
}
