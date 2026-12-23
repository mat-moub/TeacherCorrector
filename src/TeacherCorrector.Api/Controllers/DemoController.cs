using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using TeacherCorrector.Api.Auth;
using TeacherCorrector.Api.Contracts;
using TeacherCorrector.Api.Data;
using TeacherCorrector.Api.Demo;
using TeacherCorrector.Api.Services;

namespace TeacherCorrector.Api.Controllers;

/// <summary>The trial without an account. The dictation in it goes through the same routes as those of the teachers.</summary>
[ApiController]
[Route("api/demo")]
public sealed class DemoController(DemoService demo, IOptions<DemoOptions> options) : ControllerBase
{
    public const string DeviceCookie = "TeacherCorrector.Device";

    [HttpPost]
    [EnableRateLimiting(RequestLimits.Attempts)]
    public async Task<IActionResult> StartAsync(CancellationToken ct)
    {
        if (User.Identity?.IsAuthenticated == true) throw SchoolException.Conflict("Vous êtes déjà connecté. Rechargez la page.");
        var device = Guid.TryParse(Request.Cookies[DeviceCookie], out var known) ? known : Guid.NewGuid();
        await demo.StartAsync(new(RequestLimits.NetworkOf(HttpContext.Connection.RemoteIpAddress), device), ct);

        // Only useful until another trial is allowed.
        Response.Cookies.Append(DeviceCookie, device.ToString(),
            new() { HttpOnly = true, Secure = Request.IsHttps, SameSite = SameSiteMode.Strict, IsEssential = true, MaxAge = options.Value.Interval });
        return NoContent();
    }

    [Authorize(Roles = Roles.Demo)]
    [HttpGet]
    public Task<DemoDto> GetAsync(CancellationToken ct) => demo.GetAsync(ct);

    /// <summary>Erases the trial at once.</summary>
    [Authorize(Roles = Roles.Demo)]
    [HttpDelete]
    public async Task<IActionResult> EndAsync(CancellationToken ct)
    {
        await demo.EndAsync(ct);
        return NoContent();
    }
}
