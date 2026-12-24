using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TeacherCorrector.Api.Credits;
using TeacherCorrector.Api.Data;
using TeacherCorrector.Api.Services;

namespace TeacherCorrector.Api.Demo;

/// <summary>Counts what is tried without an account: the trials of a device or of a network, and the photos of a trial.</summary>
public sealed class DemoQuota(AppDbContext db, CreditService credits, IOptions<DemoOptions> options, TimeProvider clock)
{
    /// <exception cref="SchoolException">This visitor cannot start a trial now.</exception>
    public async Task CheckTrialAsync(DemoVisitor visitor, CancellationToken ct)
    {
        var since = clock.GetUtcNow().UtcDateTime - options.Value.Interval;
        var recent = await db.DemoTrials.Where(t => t.StartedUtc > since && (t.DeviceId == visitor.DeviceId || t.Address == visitor.Address))
            .OrderByDescending(t => t.StartedUtc).ToListAsync(ct);
        if (recent.Find(t => t.DeviceId == visitor.DeviceId) is { } own) throw TooSoon("Vous avez déjà fait un essai il y a peu.", own);

        // Once the oldest of these is far enough, the network has room for one more.
        if (recent.Count >= options.Value.TrialsPerAddress)
            throw TooSoon("Plusieurs essais viennent d'être faits depuis votre réseau.", recent[options.Value.TrialsPerAddress - 1]);

        if (await db.DemoTrials.CountAsync(t => t.UserId != null, ct) >= options.Value.MaxOpenTrials)
            throw SchoolException.Unavailable("Beaucoup de personnes essaient l'application en ce moment. Réessayez un peu plus tard.");
        if (await credits.CommonDemoCreditsAsync(ct) == 0)
            throw SchoolException.Unavailable("Les essais prévus pour cette semaine sont tous utilisés. Ils reprennent lundi.");
    }

    /// <summary>Counts a photo about to be stored, when it is sent from a trial. Teachers have no such limit.</summary>
    /// <exception cref="SchoolException">The trial has no photo left.</exception>
    public async Task TakePhotoAsync(string userId, CancellationToken ct)
    {
        var limit = options.Value.CopiesPerTrial;

        // Two photos can arrive together: only the change of the row tells which one took the last place.
        var taken = await db.DemoTrials.Where(t => t.UserId == userId && t.PhotosSent < limit)
            .ExecuteUpdateAsync(set => set.SetProperty(t => t.PhotosSent, t => t.PhotosSent + 1), ct);
        if (taken == 0 && await db.DemoTrials.AnyAsync(t => t.UserId == userId, ct))
            throw SchoolException.Conflict($"L'essai est limité à {limit} photos.");
    }

    /// <summary>Gives back the photos deleted from a trial, so that a mistake can be mended. The AI budget of the trial still limits what is read.</summary>
    public Task ReturnPhotosAsync(string userId, int photos, CancellationToken ct) =>
        db.DemoTrials.Where(t => t.UserId == userId && t.PhotosSent >= photos)
            .ExecuteUpdateAsync(set => set.SetProperty(t => t.PhotosSent, t => t.PhotosSent - photos), ct);

    private SchoolException TooSoon(string reason, DemoTrial trial)
    {
        var wait = trial.StartedUtc + options.Value.Interval - clock.GetUtcNow().UtcDateTime;
        var minutes = Math.Max(1, (int)Math.Ceiling(wait.TotalMinutes));
        return new(StatusCodes.Status429TooManyRequests, $"{reason} Réessayez dans {minutes} {(minutes == 1 ? "minute" : "minutes")}.");
    }
}
