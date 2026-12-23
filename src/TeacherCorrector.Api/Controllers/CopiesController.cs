using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TeacherCorrector.Api.Contracts;
using TeacherCorrector.Api.Demo;
using TeacherCorrector.Api.Reading;
using TeacherCorrector.Api.Services;

namespace TeacherCorrector.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/copies")]
public sealed class CopiesController(CopyAttributionService attributions, PageReadingService readings) : ControllerBase
{
    [HttpPut("{id:int}/student")]
    public async Task<IActionResult> AssignAsync(int id, CopyStudentRequest request, CancellationToken ct) =>
        Ok(new { StudentId = await attributions.AssignAsync(id, request, ct) });

    /// <summary>Stops the reading of the pages of a copy that are not read yet.</summary>
    [OpenToDemo]
    [HttpDelete("{id:int}/reading")]
    public async Task<IActionResult> CancelReadingAsync(int id, CancellationToken ct)
    {
        await readings.CancelAsync(id, ct);
        return NoContent();
    }
}
