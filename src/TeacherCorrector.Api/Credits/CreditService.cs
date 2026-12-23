using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TeacherCorrector.Api.Contracts;
using TeacherCorrector.Api.Data;
using TeacherCorrector.Api.Services;

namespace TeacherCorrector.Api.Credits;

/// <summary>
/// The AI credits of each teacher: the same allowance every week, from Monday, plus what an administrator adds to that
/// week. It does not check who asks: the callers do.
/// </summary>
public sealed class CreditService(AppDbContext db, AiMeter meter, IOptions<CreditOptions> options, TimeProvider clock)
{
    private const decimal MicroEurosPerEuro = 1_000_000;

    /// <summary>The week turns at midnight where the schools are.</summary>
    private static readonly TimeZoneInfo SchoolTime = TimeZoneInfo.FindSystemTimeZoneById("Europe/Paris");

    public async Task<CreditsDto> BalanceAsync(string teacherId, CancellationToken ct) => (await BalancesAsync([teacherId], ct))[teacherId];

    public async Task<Dictionary<string, CreditsDto>> BalancesAsync(IReadOnlyCollection<string> teacherIds, CancellationToken ct)
    {
        var week = CurrentWeek();
        var spent = await db.AiCharges.Where(c => c.WeekStart == week && teacherIds.Contains(c.TeacherId))
            .GroupBy(c => c.TeacherId).Select(g => new { g.Key, Total = g.Sum(c => c.MicroEuros) }).ToDictionaryAsync(g => g.Key, g => g.Total, ct);
        var granted = await db.CreditGrants.Where(g => g.WeekStart == week && teacherIds.Contains(g.TeacherId))
            .GroupBy(g => g.TeacherId).Select(g => new { g.Key, Total = g.Sum(c => c.Credits) }).ToDictionaryAsync(g => g.Key, g => g.Total, ct);
        return teacherIds.ToDictionary(id => id, id => ToBalance(spent.GetValueOrDefault(id), granted.GetValueOrDefault(id), week));
    }

    /// <summary>The teachers for whom nothing more can be asked this week.</summary>
    public async Task<List<string>> ExhaustedTeacherIdsAsync(CancellationToken ct)
    {
        var week = CurrentWeek();
        var spenders = await db.AiCharges.Where(c => c.WeekStart == week).Select(c => c.TeacherId).Distinct().ToListAsync(ct);
        return [.. (await BalancesAsync(spenders, ct)).Where(b => b.Value.Remaining == 0).Select(b => b.Key)];
    }

    /// <summary>
    /// Runs AI calls on behalf of a teacher and charges them what was billed, even when the work fails. A call started
    /// with a little credit left is completed.
    /// </summary>
    /// <exception cref="SchoolException">No credit is left.</exception>
    public async Task<T> SpendAsync<T>(string teacherId, Func<Task<T>> work, CancellationToken ct)
    {
        if ((await BalanceAsync(teacherId, ct)).Remaining == 0)
            throw SchoolException.Conflict("Les crédits IA de la semaine sont épuisés. Ils reviennent lundi, et l'administrateur peut en attribuer d'autres.");
        try
        {
            return await work();
        }
        finally
        {
            await ChargeAsync(teacherId);
        }
    }

    /// <summary>Adds credits to the current week of an account.</summary>
    public async Task GrantAsync(string teacherId, int credits, CancellationToken ct)
    {
        if (!await db.Users.AnyAsync(u => u.Id == teacherId, ct)) throw SchoolException.NotFound();
        db.CreditGrants.Add(new() { TeacherId = teacherId, WeekStart = CurrentWeek(), Credits = credits, CreatedUtc = clock.GetUtcNow().UtcDateTime });
        await db.SaveChangesAsync(ct);
    }

    private async Task ChargeAsync(string teacherId)
    {
        var cost = meter.Take();
        if (cost == 0) return;
        db.AiCharges.Add(new() { TeacherId = teacherId, WeekStart = CurrentWeek(), MicroEuros = cost, CreatedUtc = clock.GetUtcNow().UtcDateTime });
        // Not cancelled with the request: the calls are billed whatever happens next.
        await db.SaveChangesAsync(CancellationToken.None);
    }

    /// <summary>A credit started is a credit used, so that nothing left to spend shows as zero.</summary>
    private CreditsDto ToBalance(long spentMicroEuros, int granted, DateOnly week)
    {
        var total = (int)(options.Value.WeeklyBudgetInEuros / options.Value.EurosPerCredit) + granted;
        var used = (int)Math.Ceiling(spentMicroEuros / (options.Value.EurosPerCredit * MicroEurosPerEuro));
        return new(Math.Max(0, total - used), total, week.AddDays(7));
    }

    /// <summary>The Monday of this week.</summary>
    private DateOnly CurrentWeek()
    {
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(clock.GetUtcNow(), SchoolTime).DateTime);
        return today.AddDays(-(((int)today.DayOfWeek + 6) % 7));
    }
}
