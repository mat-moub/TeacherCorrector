using System.Globalization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TeacherCorrector.Api.Auth;
using TeacherCorrector.Api.Contracts;
using TeacherCorrector.Api.Data;
using TeacherCorrector.Api.Foundry;
using TeacherCorrector.Api.Services;

namespace TeacherCorrector.Api.Demo;

/// <summary>
/// Lets someone grade a dictation without an account. A trial is a temporary account that nobody can sign in to, with a
/// class of invented pupils: the screens and the access rules are then those of the teachers.
/// </summary>
public sealed class DemoService(AppDbContext db, UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn, SchoolAccess access,
    ICurrentUser current, DemoQuota quota, DemoCleaner cleaner, IOptions<DemoOptions> options, IOptions<FoundryOptions> foundry, TimeProvider clock)
{
    /// <summary>One trial starts at a time: requests sent together would otherwise all find the quota free.</summary>
    private static readonly SemaphoreSlim Door = new(1);

    public bool IsOpen => options.Value.IsOpen && foundry.Value.IsConfigured;

    /// <summary>Opens a trial and signs the visitor in to it.</summary>
    public async Task StartAsync(DemoVisitor visitor, CancellationToken ct)
    {
        if (!IsOpen) throw new SchoolException(StatusCodes.Status403Forbidden, "L'essai sans compte n'est pas ouvert.");
        await Door.WaitAsync(ct);
        ApplicationUser user;
        try
        {
            await quota.CheckTrialAsync(visitor, ct);
            user = await CreateAsync(visitor, ct);
        }
        finally
        {
            Door.Release();
        }

        // Closing the browser must not lose a trial that cannot be started again at once.
        await signIn.SignInAsync(user, new AuthenticationProperties { IsPersistent = true, ExpiresUtc = clock.GetUtcNow().AddHours(options.Value.HoursKept) });
    }

    /// <summary>The trial of the person asking.</summary>
    public async Task<DemoDto> GetAsync(CancellationToken ct)
    {
        var userId = current.Id;
        var trial = await db.DemoTrials.AsNoTracking().SingleOrDefaultAsync(t => t.UserId == userId, ct) ?? throw SchoolException.NotFound();
        var assignmentId = await access.Assignments.Select(a => a.Id).SingleAsync(ct);
        return new(assignmentId, Math.Max(0, options.Value.CopiesPerTrial - trial.PhotosSent), DateTime.SpecifyKind(trial.EndsUtc, DateTimeKind.Utc));
    }

    /// <summary>Erases the trial of the person asking. It still counts in their quota.</summary>
    public async Task EndAsync(CancellationToken ct)
    {
        await cleaner.DeleteAccountAsync(current.Id, ct);
        await signIn.SignOutAsync();
    }

    private async Task<ApplicationUser> CreateAsync(DemoVisitor visitor, CancellationToken ct)
    {
        var user = new ApplicationUser();
        await db.InTransactionAsync(async () =>
        {
            // The address leads nowhere and there is no password: the only way in is the cookie given now.
            user = new() { FirstName = "Essai" };
            user.Email = user.UserName = $"{Guid.NewGuid():N}@demo.invalid";
            Check(await users.CreateAsync(user));
            Check(await users.AddToRoleAsync(user, Roles.Demo));
            db.Classrooms.Add(CreateClassroom(user.Id));
            var now = clock.GetUtcNow().UtcDateTime;
            db.DemoTrials.Add(new() { UserId = user.Id, Address = visitor.Address, DeviceId = visitor.DeviceId, StartedUtc = now, EndsUtc = now.AddHours(options.Value.HoursKept) });
            await db.SaveChangesAsync(ct);
        }, ct);
        return user;
    }

    /// <summary>A pupil for each copy, numbered: the visitor has no name to type.</summary>
    private Classroom CreateClassroom(string teacherId)
    {
        var classroom = new Classroom { Name = "Classe d’essai", Level = SchoolLevel.CE2, TeacherId = teacherId };
        classroom.Students.AddRange(Enumerable.Range(1, options.Value.CopiesPerTrial)
            .Select(number => new Student { FirstName = string.Create(CultureInfo.InvariantCulture, $"Élève {number}"), LastName = "" }));
        classroom.Assignments.Add(new() { Title = "Dictée d’essai", GivenOn = SchoolCalendar.Today(clock) });
        return classroom;
    }

    private static void Check(IdentityResult result)
    {
        if (!result.Succeeded) throw new InvalidOperationException("The trial could not be opened: " + result.Errors.First().Code);
    }
}
