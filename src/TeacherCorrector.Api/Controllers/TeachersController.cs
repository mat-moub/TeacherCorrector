using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TeacherCorrector.Api.Data;
using TeacherCorrector.Api.Services;

namespace TeacherCorrector.Api.Controllers;

public sealed record TeacherDto(string Id, string FirstName, string LastName, string Email, bool IsActive, bool IsAdministrator, int Classrooms);

/// <param name="Password">Required for a new account; on an existing one, replaces the password when given.</param>
public sealed record TeacherRequest([Required, StringLength(100)] string FirstName, [Required, StringLength(100)] string LastName,
    [Required, EmailAddress, StringLength(256)] string Email, string? Password, bool IsActive = true);

[ApiController]
[Authorize(Roles = Roles.Administrator)]
[Route("api/teachers")]
public sealed class TeachersController(AppDbContext db, UserManager<ApplicationUser> users, SchoolAccess access) : ControllerBase
{
    [HttpGet]
    public async Task<List<TeacherDto>> ListAsync(CancellationToken ct)
    {
        var administrators = (await users.GetUsersInRoleAsync(Roles.Administrator)).Select(u => u.Id).ToHashSet();
        var rows = await db.Users.OrderBy(u => u.LastName).ThenBy(u => u.FirstName)
            .Select(u => new { User = u, Classrooms = db.Classrooms.Count(c => c.TeacherId == u.Id) }).ToListAsync(ct);
        return [.. rows.Select(r => new TeacherDto(r.User.Id, r.User.FirstName, r.User.LastName, r.User.Email!, r.User.IsActive,
            administrators.Contains(r.User.Id), r.Classrooms))];
    }

    [HttpPost]
    public async Task<IActionResult> CreateAsync(TeacherRequest request, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(request.Password)) throw SchoolException.Invalid("Choisissez un mot de passe provisoire.");
        var email = request.Email.Trim();
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            IsActive = request.IsActive
        };
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        Check(await users.CreateAsync(user, request.Password));
        Check(await users.AddToRoleAsync(user, Roles.Teacher));
        await transaction.CommitAsync(ct);
        return StatusCode(StatusCodes.Status201Created, new { user.Id });
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateAsync(string id, TeacherRequest request, CancellationToken ct)
    {
        var user = await users.FindByIdAsync(id) ?? throw SchoolException.NotFound();
        if (id == access.UserId && !request.IsActive) throw SchoolException.Invalid("Vous ne pouvez pas désactiver votre propre compte.");
        var email = request.Email.Trim();
        var deactivated = user.IsActive && !request.IsActive;
        (user.FirstName, user.LastName, user.Email, user.UserName) = (request.FirstName.Trim(), request.LastName.Trim(), email, email);
        user.IsActive = request.IsActive;

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        Check(await users.UpdateAsync(user));
        if (!string.IsNullOrEmpty(request.Password))
            Check(await users.ResetPasswordAsync(user, await users.GeneratePasswordResetTokenAsync(user), request.Password));
        if (deactivated) Check(await users.UpdateSecurityStampAsync(user));
        await transaction.CommitAsync(ct);
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteAsync(string id, CancellationToken ct)
    {
        var user = await users.FindByIdAsync(id) ?? throw SchoolException.NotFound();
        if (id == access.UserId) throw SchoolException.Invalid("Vous ne pouvez pas supprimer votre propre compte.");
        if (await db.Classrooms.AnyAsync(c => c.TeacherId == id, ct))
            throw SchoolException.Conflict("Ce compte a encore des classes. Confiez-les à quelqu'un d'autre, ou désactivez le compte.");
        Check(await users.DeleteAsync(user));
        return NoContent();
    }

    private static void Check(IdentityResult result)
    {
        if (!result.Succeeded) throw SchoolException.Invalid(result.Errors.First().Description);
    }
}
