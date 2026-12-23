using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using TeacherCorrector.Api.Auth;
using TeacherCorrector.Api.Contracts;
using TeacherCorrector.Api.Services;

namespace TeacherCorrector.Api.Controllers;

/// <summary>The school of the person asking: joining and leaving it and, for its head, its code and its teachers.</summary>
[ApiController]
[Authorize]
[Route("api/school")]
public sealed class SchoolController(MembershipService memberships) : ControllerBase
{
    /// <summary>No content without a school: working on one's own is not an error.</summary>
    [HttpGet]
    public async Task<ActionResult<MySchoolDto?>> GetAsync(CancellationToken ct) => await memberships.GetAsync(ct) is { } school ? school : NoContent();

    /// <summary>Changes nothing. A POST, to keep the code out of the addresses that servers log.</summary>
    [HttpPost("preview")]
    [EnableRateLimiting(RequestLimits.Attempts)]
    public Task<SchoolPreviewDto> PreviewAsync(SchoolCodeRequest request, CancellationToken ct) => memberships.PreviewAsync(request.Code, ct);

    [HttpPut]
    [EnableRateLimiting(RequestLimits.Attempts)]
    public async Task<IActionResult> JoinAsync(SchoolCodeRequest request, CancellationToken ct)
    {
        await memberships.JoinAsync(request.Code, ct);
        return NoContent();
    }

    [HttpDelete]
    public async Task<IActionResult> LeaveAsync(CancellationToken ct)
    {
        await memberships.LeaveAsync(ct);
        return NoContent();
    }

    /// <summary>Draws another code, shown with the school.</summary>
    [HttpPost("code")]
    public async Task<IActionResult> RenewCodeAsync(CancellationToken ct)
    {
        await memberships.RenewCodeAsync(ct);
        return NoContent();
    }

    [HttpGet("teachers")]
    public Task<List<SchoolTeacherDto>> TeachersAsync(CancellationToken ct) => memberships.ListTeachersAsync(ct);

    [HttpDelete("teachers/{id}")]
    public async Task<IActionResult> RemoveTeacherAsync(string id, CancellationToken ct)
    {
        await memberships.RemoveTeacherAsync(id, ct);
        return NoContent();
    }
}
