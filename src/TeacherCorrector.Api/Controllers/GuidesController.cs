using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TeacherCorrector.Api.Contracts;
using TeacherCorrector.Api.Data;
using TeacherCorrector.Api.Guides;

namespace TeacherCorrector.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/guides")]
public sealed class GuidesController(GuideService guides, ExampleService examples) : ControllerBase
{
    [HttpGet]
    public Task<GuidesDto> GetAsync(CancellationToken ct) => guides.GetAsync(ct);

    /// <summary>No longer proposes a guide.</summary>
    [HttpDelete("{guide}")]
    public async Task<IActionResult> HideAsync(Guide guide, CancellationToken ct)
    {
        await guides.HideAsync(guide, ct);
        return NoContent();
    }

    /// <summary>Gives the example class to the person asking, new again when they already had it.</summary>
    [HttpPost("example")]
    public async Task<IActionResult> CreateExampleAsync(CancellationToken ct)
    {
        await examples.CreateAsync(ct);
        return NoContent();
    }

    [HttpDelete("example")]
    public async Task<IActionResult> DeleteExampleAsync(CancellationToken ct)
    {
        await examples.DeleteAsync(ct);
        return NoContent();
    }
}
