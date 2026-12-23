using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TeacherCorrector.Api.Auth;
using TeacherCorrector.Api.Contracts;
using TeacherCorrector.Api.Credits;
using TeacherCorrector.Api.Data;
using TeacherCorrector.Api.Guides;

namespace TeacherCorrector.Api.Services;

/// <summary>Manages the accounts. Only administrators reach it: the controller enforces the role.</summary>
public sealed class TeacherService(AppDbContext db, UserManager<ApplicationUser> users, ICurrentUser current, CreditService credits, ExampleService examples)
{
    public async Task<List<TeacherDto>> ListAsync(CancellationToken ct)
    {
        var administrators = (await users.GetUsersInRoleAsync(Roles.Administrator)).Select(u => u.Id).ToHashSet();
        var rows = await db.Users.Where(u => !db.DemoTrials.Any(t => t.UserId == u.Id)).OrderBy(u => u.LastName).ThenBy(u => u.FirstName)
            .Select(u => new { User = u, IsHead = db.Schools.Any(s => s.HeadId == u.Id), Classrooms = db.Classrooms.Count(c => c.TeacherId == u.Id && !c.IsExample) })
            .ToListAsync(ct);
        var balances = await credits.BalancesAsync([.. rows.Select(r => r.User.Id)], ct);
        return [.. rows.Select(r => new TeacherDto(r.User.Id, r.User.FirstName, r.User.LastName, r.User.Email!, r.User.IsActive,
            administrators.Contains(r.User.Id), r.User.SchoolId, r.IsHead, r.User.EmailConfirmed, r.Classrooms, balances[r.User.Id]))];
    }

    public async Task<string> CreateAsync(TeacherRequest request, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(request.Password)) throw SchoolException.Invalid("Choisissez un mot de passe provisoire.");
        if (request.SchoolId is { } schoolId && !await db.Schools.AnyAsync(s => s.Id == schoolId, ct)) throw SchoolException.Invalid("Cette école n'existe plus.");
        var id = string.Empty;
        await db.InTransactionAsync(async () =>
        {
            var user = new ApplicationUser { EmailConfirmed = true, SchoolId = request.SchoolId };
            Apply(user, request);
            Check(await users.CreateAsync(user, request.Password));
            Check(await users.AddToRoleAsync(user, Roles.Teacher));
            id = user.Id;
        }, ct);
        return id;
    }

    public async Task UpdateAsync(string id, TeacherRequest request, CancellationToken ct)
    {
        if (id == current.Id && !request.IsActive) throw SchoolException.Invalid("Vous ne pouvez pas désactiver votre propre compte.");
        await db.InTransactionAsync(async () =>
        {
            var user = await FindAsync(id);
            var deactivated = user.IsActive && !request.IsActive;
            Apply(user, request);
            Check(await users.UpdateAsync(user));
            if (!string.IsNullOrEmpty(request.Password))
                Check(await users.ResetPasswordAsync(user, await users.GeneratePasswordResetTokenAsync(user), request.Password));
            // A new stamp ends the sessions still open on that account.
            if (deactivated) Check(await users.UpdateSecurityStampAsync(user));
        }, ct);
    }

    public async Task DeleteAsync(string id, CancellationToken ct)
    {
        var user = await FindAsync(id);
        if (id == current.Id) throw SchoolException.Invalid("Vous ne pouvez pas supprimer votre propre compte.");
        if (await db.Schools.AnyAsync(s => s.HeadId == id, ct))
            throw SchoolException.Conflict("Cette personne dirige une école. Nommez d'abord un autre chef d'établissement.");
        if (await db.Classrooms.AnyAsync(c => c.TeacherId == id && !c.IsExample, ct))
            throw SchoolException.Conflict("Ce compte a encore des classes. Confiez-les à quelqu'un d'autre, ou désactivez le compte.");
        await examples.DeleteOfAsync(id, ct);
        Check(await users.DeleteAsync(user));
    }

    private static void Apply(ApplicationUser user, TeacherRequest request)
    {
        // People sign in with their address: it is also the user name.
        user.Email = user.UserName = request.Email.Trim();
        user.FirstName = request.FirstName.Trim();
        user.LastName = request.LastName.Trim();
        user.IsActive = request.IsActive;
    }

    private static void Check(IdentityResult result)
    {
        if (!result.Succeeded) throw SchoolException.Invalid(result.Errors.First().Description);
    }

    private async Task<ApplicationUser> FindAsync(string id) => await users.FindByIdAsync(id) ?? throw SchoolException.NotFound();
}
