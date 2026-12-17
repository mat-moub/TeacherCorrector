using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using TeacherCorrector.Api.Data;
using TeacherCorrector.Api.Services;

namespace TeacherCorrector.Api.Controllers;

public sealed record LoginRequest([Required] string Email, [Required] string Password, bool Remember);
public sealed record PasswordRequest([Required] string CurrentPassword, [Required] string NewPassword);
public sealed record SessionDto(string Id, string FirstName, string LastName, string Email, bool IsAdministrator);

[ApiController]
[Route("api/session")]
public sealed class SessionController(UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn) : ControllerBase
{
    /// <summary>The signed-in person, or no content: asking who is signed in is not an error.</summary>
    [HttpGet]
    public async Task<ActionResult<SessionDto?>> GetAsync() =>
        await users.GetUserAsync(User) is { } user ? await SessionAsync(user) : NoContent();

    [HttpPost]
    public async Task<SessionDto> LoginAsync(LoginRequest request)
    {
        // The same answer whatever is wrong: it must not tell which addresses have an account.
        var refusal = new SchoolException(StatusCodes.Status401Unauthorized, "Adresse e-mail ou mot de passe incorrect.");
        if (await users.FindByEmailAsync(request.Email.Trim()) is not { IsActive: true } user) throw refusal;
        var result = await signIn.PasswordSignInAsync(user, request.Password, request.Remember, lockoutOnFailure: true);
        if (result.IsLockedOut)
            throw new SchoolException(StatusCodes.Status429TooManyRequests, "Trop d'essais. Réessayez dans 10 minutes.");
        return result.Succeeded ? await SessionAsync(user) : throw refusal;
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

    private async Task<SessionDto> SessionAsync(ApplicationUser user) =>
        new(user.Id, user.FirstName, user.LastName, user.Email!, await users.IsInRoleAsync(user, Roles.Administrator));
}
