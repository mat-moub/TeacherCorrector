using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using TeacherCorrector.Api.Data;
using TeacherCorrector.Api.Demo;

namespace TeacherCorrector.Api.Auth;

public static class IdentitySetup
{
    /// <summary>Accounts, the session cookie and the identity of the person asking.</summary>
    public static IServiceCollection AddSchoolIdentity(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddIdentity<ApplicationUser, IdentityRole>(ConfigureAccounts)
            .AddEntityFrameworkStores<AppDbContext>()
            .AddErrorDescriber<FrenchIdentityErrors>()
            .AddDefaultTokenProviders();
        services.ConfigureApplicationCookie(ConfigureCookie);
        // A deactivated account or a new password ends the other sessions within a minute.
        services.Configure<SecurityStampValidatorOptions>(options => options.ValidationInterval = TimeSpan.FromMinutes(1));
        // Shared hosting may not keep the default key folder: people would be signed out at each restart or deployment.
        services.AddDataProtection().SetApplicationName("TeacherCorrector").PersistKeysToDbContext<AppDbContext>();
        services.AddAuthorization(options => options.DefaultPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().RequireAssertion(IsOpenTo).Build());
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, HttpCurrentUser>();
        services.AddScoped<AdministratorSeeder>();
        services.Configure<RegistrationOptions>(configuration.GetSection("Registration"));
        services.AddSingleton<MailboxProtection>();
        services.AddScoped<AccountMails>();
        services.AddScoped<RegistrationService>();
        services.AddScoped<PasswordResetService>();
        services.AddRequestLimits();
        return services;
    }

    /// <summary>A visitor of the demo is refused wherever nothing says otherwise: a new route is closed to them until it is opened.</summary>
    private static bool IsOpenTo(AuthorizationHandlerContext context) =>
        !context.User.IsInRole(Roles.Demo) || (context.Resource as HttpContext)?.GetEndpoint()?.Metadata.GetMetadata<OpenToDemoAttribute>() is not null;

    private static void ConfigureAccounts(IdentityOptions options)
    {
        // Length protects better than imposed characters, and is easier to remember.
        options.Password.RequiredLength = 10;
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;
        options.User.RequireUniqueEmail = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(10);
    }

    private static void ConfigureCookie(CookieAuthenticationOptions options)
    {
        options.Cookie.Name = "TeacherCorrector";
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.ExpireTimeSpan = TimeSpan.FromDays(7);
        // The web app shows its own sign-in page: the API answers with a status, never a redirect.
        options.Events.OnRedirectToLogin = context => AnswerAsync(context, StatusCodes.Status401Unauthorized);
        options.Events.OnRedirectToAccessDenied = context => AnswerAsync(context, StatusCodes.Status403Forbidden);
    }

    private static Task AnswerAsync(RedirectContext<CookieAuthenticationOptions> context, int status)
    {
        context.Response.StatusCode = status;
        return Task.CompletedTask;
    }
}
