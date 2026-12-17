using Microsoft.AspNetCore.Identity;
using TeacherCorrector.Api.Data;

namespace TeacherCorrector.Api.Auth;

/// <summary>Creates the roles, and the first administrator from the "Admin" section while there is none.</summary>
public sealed class AdministratorSeeder(UserManager<ApplicationUser> users, RoleManager<IdentityRole> roles, IConfiguration configuration,
    ILogger<AdministratorSeeder> logger)
{
    public async Task SeedAsync()
    {
        foreach (var role in new[] { Roles.Administrator, Roles.Teacher })
            if (!await roles.RoleExistsAsync(role)) Check(await roles.CreateAsync(new IdentityRole(role)));

        if ((await users.GetUsersInRoleAsync(Roles.Administrator)).Count > 0) return;
        if (configuration["Admin:Email"] is not { Length: > 0 } email || configuration["Admin:Password"] is not { Length: > 0 } password)
        {
            logger.LogWarning("There is no administrator yet: set Admin:Email and Admin:Password, then restart");
            return;
        }

        var admin = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true, FirstName = "Compte", LastName = "Administrateur" };
        Check(await users.CreateAsync(admin, password));
        Check(await users.AddToRoleAsync(admin, Roles.Administrator));
        logger.LogInformation("The first administrator was created");
    }

    private static void Check(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException("The administrator could not be set up: " + string.Join(" ", result.Errors.Select(e => e.Description)));
    }
}
