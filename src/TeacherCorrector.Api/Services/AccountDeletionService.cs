using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TeacherCorrector.Api.Auth;
using TeacherCorrector.Api.Data;

namespace TeacherCorrector.Api.Services;

/// <summary>Deletes the account of the person asking, with their classes, pupils, copies and photos.</summary>
public sealed class AccountDeletionService(AppDbContext db, SchoolAccess access, ICurrentUser current, UserManager<ApplicationUser> users,
    SignInManager<ApplicationUser> signIn, ClassroomService classrooms)
{
    /// <param name="password">Asked again: a session left open must not be enough.</param>
    public async Task DeleteAsync(string password, CancellationToken ct)
    {
        var user = await users.FindByIdAsync(current.Id) ?? throw SchoolException.NotFound();
        var check = await signIn.CheckPasswordSignInAsync(user, password, lockoutOnFailure: true);
        if (check.IsLockedOut) throw new SchoolException(StatusCodes.Status429TooManyRequests, "Trop d'essais. Réessayez dans 10 minutes.");
        if (!check.Succeeded) throw SchoolException.Invalid("Le mot de passe est incorrect.");
        if (await users.IsInRoleAsync(user, Roles.Administrator)) throw SchoolException.Conflict("Le compte de l'administrateur ne peut pas être supprimé.");
        if (await db.Schools.AnyAsync(s => s.HeadId == user.Id, ct))
            throw SchoolException.Conflict("Vous dirigez une école. L'administrateur doit d'abord nommer un autre chef d'établissement.");

        // The classes first: if something fails in between, the account is still there to ask again.
        await classrooms.DeleteWithContentAsync(access.Classrooms.Where(c => c.TeacherId == user.Id), ct);
        var result = await users.DeleteAsync(user);
        if (!result.Succeeded) throw SchoolException.Conflict("Votre compte a changé entre-temps. Réessayez.");
        await signIn.SignOutAsync();
    }
}
