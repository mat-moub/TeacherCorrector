using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TeacherCorrector.Api.Data;
using TeacherCorrector.Api.Services;

namespace TeacherCorrector.Api.Demo;

/// <summary>
/// Erases the trials with their copies and photos. It works for the application and not for a user: it only ever reaches
/// the accounts of the demo, without <see cref="SchoolAccess"/>.
/// </summary>
public sealed class DemoCleaner(AppDbContext db, UserManager<ApplicationUser> users, ClassroomService classrooms, TimeProvider clock, ILogger<DemoCleaner> logger)
{
    /// <summary>Erases every trial whose time is over, and forgets which network and device it came from.</summary>
    public async Task DeleteEndedAsync(CancellationToken ct)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        foreach (var trial in await db.DemoTrials.AsNoTracking().Where(t => t.EndsUtc <= now).Select(t => new { t.Id, t.UserId }).ToListAsync(ct))
        {
            try
            {
                if (trial.UserId is not null) await DeleteAccountAsync(trial.UserId, ct);
                await db.DemoTrials.Where(t => t.Id == trial.Id).ExecuteDeleteAsync(ct);
            }
            catch (Exception e) when (!ct.IsCancellationRequested)
            {
                // Tried again at the next round. It must not keep the photos of the others.
                logger.LogError(e, "Trial {TrialId} could not be erased", trial.Id);
                db.ChangeTracker.Clear();
            }
        }
    }

    /// <summary>Erases the account of a trial with everything in it. The trial itself stays, to count in the quota.</summary>
    public async Task DeleteAccountAsync(string userId, CancellationToken ct)
    {
        if (!await db.DemoTrials.AnyAsync(t => t.UserId == userId, ct)) throw SchoolException.NotFound();

        // The classes first: if something fails in between, the account is still there to start again.
        await classrooms.DeleteWithContentAsync(db.Classrooms.Where(c => c.TeacherId == userId), ct);
        if (await users.FindByIdAsync(userId) is not { } user) return;
        var result = await users.DeleteAsync(user);
        if (!result.Succeeded) throw SchoolException.Conflict("L'essai a changé entre-temps. Réessayez.");
    }
}
