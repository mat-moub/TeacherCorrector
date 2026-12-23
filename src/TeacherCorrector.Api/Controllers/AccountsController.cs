using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using TeacherCorrector.Api.Auth;
using TeacherCorrector.Api.Contracts;
using TeacherCorrector.Api.Demo;
using TeacherCorrector.Api.Mail;
using TeacherCorrector.Api.Services;

namespace TeacherCorrector.Api.Controllers;

/// <summary>What people do with their own account without the administrator. The session has its own controller.</summary>
[ApiController]
[Route("api/account")]
public sealed class AccountsController(RegistrationService registration, PasswordResetService passwords) : ControllerBase
{
    [HttpGet("options")]
    public AccountOptionsDto GetOptions([FromServices] IOptions<MailOptions> mail, [FromServices] DemoService demo) =>
        new(registration.IsOpen, passwords.IsAvailable, mail.Value.ContactAddress is { Length: > 0 } contact ? contact : null, demo.IsOpen);

    [HttpPost]
    [EnableRateLimiting(RequestLimits.Messages)]
    public async Task<IActionResult> SignUpAsync(SignUpRequest request, CancellationToken ct)
    {
        await registration.SignUpAsync(request, ct);
        return Accepted();
    }

    [HttpPost("confirmation")]
    [EnableRateLimiting(RequestLimits.Attempts)]
    public async Task<IActionResult> ConfirmAsync(AccountLinkRequest request)
    {
        await registration.ConfirmAsync(request);
        return NoContent();
    }

    /// <summary>The same answer with and without an account.</summary>
    [HttpPost("password-reset")]
    [EnableRateLimiting(RequestLimits.Messages)]
    public IActionResult AskPasswordReset(PasswordResetRequest request)
    {
        if (!passwords.IsAvailable) throw SchoolException.Unavailable("L'envoi d'e-mails n'est pas en place. Adressez-vous à l'administrateur.");
        Response.OnCompleted(() => passwords.SendLinkAsync(request.Email));
        return Accepted();
    }

    [HttpPut("password")]
    [EnableRateLimiting(RequestLimits.Attempts)]
    public async Task<IActionResult> ResetPasswordAsync(AccountLinkRequest request)
    {
        await passwords.ResetAsync(request);
        return NoContent();
    }

    [Authorize]
    [HttpDelete]
    [EnableRateLimiting(RequestLimits.Attempts)]
    public async Task<IActionResult> DeleteAsync(AccountDeletionRequest request, [FromServices] AccountDeletionService deletion, CancellationToken ct)
    {
        await deletion.DeleteAsync(request.Password, ct);
        return NoContent();
    }
}
