using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using TeacherCorrector.Api.Auth;
using TeacherCorrector.Api.Contracts;
using TeacherCorrector.Api.Data;
using TeacherCorrector.Api.Services;

namespace TeacherCorrector.Api.Controllers;

[ApiController]
[Route("api/session")]
public sealed class SessionController(UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn, MembershipService memberships, RegistrationService registration) : ControllerBase
{
    /// <summary>The signed-in person, or no content: asking who is signed in is not an error.</summary>
    [HttpGet]
    public async Task<ActionResult<SessionDto?>> GetAsync(CancellationToken ct) =>
        await users.GetUserAsync(User) is { } user ? await SessionAsync(user, ct) : NoContent();

    [HttpPost]
    [EnableRateLimiting(RequestLimits.Attempts)]
    public async Task<SessionDto> LoginAsync(LoginRequest request, CancellationToken ct)
    {
        // The same answer whatever is wrong: it must not tell which addresses have an account.
        var refusal = new SchoolException(StatusCodes.Status401Unauthorized, "Adresse e-mail ou mot de passe incorrect.");
        if (await users.FindByEmailAsync(request.Email.Trim()) is not { IsActive: true } user)
        {
            // Takes as long as checking a password, which would tell it otherwise.
            users.PasswordHasher.HashPassword(new(), request.Password);
            throw refusal;
        }

        var result = await signIn.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
        if (result.IsLockedOut)
            throw new SchoolException(StatusCodes.Status429TooManyRequests, "Trop d'essais. Réessayez dans 10 minutes.");
        if (!result.Succeeded) throw refusal;
        if (!user.EmailConfirmed)
        {
            await registration.SendAnotherLinkAsync(user, ct);
            throw new SchoolException(StatusCodes.Status403Forbidden, "Confirmez d'abord votre adresse : un nouveau lien vient de vous être envoyé par e-mail.");
        }

        await signIn.SignInAsync(user, request.Remember);
        return await SessionAsync(user, ct);
    }

    [HttpDelete]
    public async Task<IActionResult> LogoutAsync()
    {
        await signIn.SignOutAsync();
        return NoContent();
    }

    [Authorize]
    [HttpPut("password")]
    public async Task<IActionResult> ChangePasswordAsync(PasswordRequest request)
    {
        var user = await users.GetUserAsync(User) ?? throw SchoolException.NotFound();
        var result = await users.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (!result.Succeeded) throw SchoolException.Invalid(result.Errors.First().Description);
        await signIn.RefreshSignInAsync(user);
        return NoContent();
    }

    private async Task<SessionDto> SessionAsync(ApplicationUser user, CancellationToken ct) =>
        new(user.Id, user.FirstName, user.LastName, user.Email!, await users.IsInRoleAsync(user, Roles.Administrator), await memberships.IsHeadAsync(user.Id, ct),
            await users.IsInRoleAsync(user, Roles.Demo));
}
