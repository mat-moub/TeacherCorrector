using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TeacherCorrector.Api.Contracts;
using TeacherCorrector.Api.Data;
using TeacherCorrector.Api.Services;

namespace TeacherCorrector.Api.Credits;

/// <summary>
/// The AI credits of each teacher: the same allowance every week, from Monday, plus what an administrator adds to that
/// week. Teachers without a school have a smaller one, taken from a budget they share, and so do the trials without an account.
/// It does not check who asks: the callers do.
/// </summary>
public sealed class CreditService(AppDbContext db, AiMeter meter, IOptions<CreditOptions> options, TimeProvider clock)
{
    private const decimal MicroEurosPerEuro = 1_000_000;

    public async Task<CreditsDto> BalanceAsync(string teacherId, CancellationToken ct) => (await BalancesAsync([teacherId], ct))[teacherId];

    public async Task<Dictionary<string, CreditsDto>> BalancesAsync(IReadOnlyCollection<string> teacherIds, CancellationToken ct)
    {
        var week = CurrentWeek();
        var spent = await db.AiCharges.Where(c => c.WeekStart == week && teacherIds.Contains(c.TeacherId!))
            .GroupBy(c => c.TeacherId!).Select(g => new { g.Key, Total = g.Sum(c => c.MicroEuros) }).ToDictionaryAsync(g => g.Key, g => g.Total, ct);
        var granted = await db.CreditGrants.Where(g => g.WeekStart == week && teacherIds.Contains(g.TeacherId))
            .GroupBy(g => g.TeacherId).Select(g => new { g.Key, Total = g.Sum(c => c.Credits) }).ToDictionaryAsync(g => g.Key, g => g.Total, ct);
        var demos = await db.DemoTrials.Where(t => teacherIds.Contains(t.UserId!)).Select(t => t.UserId!).ToHashSetAsync(ct);
        var commonDemo = demos.Count > 0 ? await CommonDemoCreditsAsync(ct) : 0;
        var alone = await db.Users.Where(u => u.SchoolId == null && teacherIds.Contains(u.Id)).Select(u => u.Id).ToHashSetAsync(ct);
        var common = alone.Count > 0 ? await CommonCreditsAsync(week, ct) : 0;
        return teacherIds.ToDictionary(id => id, id =>
        {
            var (used, added) = (spent.GetValueOrDefault(id), granted.GetValueOrDefault(id));
            if (demos.Contains(id)) return ToDemoBalance(used, commonDemo, week);
            return alone.Contains(id) ? ToBalanceWithoutSchool(used, added, common, week) : ToBalance(used, added, week);
        });
    }

    /// <summary>The teachers for whom nothing more can be asked this week.</summary>
    public async Task<List<string>> ExhaustedTeacherIdsAsync(CancellationToken ct)
    {
        var week = CurrentWeek();
        var isCommonBudgetSpent = await CommonCreditsAsync(week, ct) == 0;
        var suspects = await db.Users.Where(u => db.AiCharges.Any(c => c.WeekStart == week && c.TeacherId == u.Id) || (isCommonBudgetSpent && u.SchoolId == null)
                || db.DemoTrials.Any(t => t.UserId == u.Id))
            .Select(u => u.Id).ToListAsync(ct);
        return [.. (await BalancesAsync(suspects, ct)).Where(b => b.Value.Remaining == 0).Select(b => b.Key)];
    }

    /// <summary>What the trials without an account can still spend together this week.</summary>
    public async Task<int> CommonDemoCreditsAsync(CancellationToken ct)
    {
        var week = CurrentWeek();
        var spent = await db.AiCharges.Where(c => c.WeekStart == week && c.IsFromDemoBudget).SumAsync(c => c.MicroEuros, ct);
        return Left(ToCredits(options.Value.CommonDemoBudgetInEuros), spent);
    }

    /// <summary>
    /// Runs AI calls on behalf of a teacher and charges them what was billed, even when the work fails. A call started
    /// with a little credit left is completed.
    /// </summary>
    /// <exception cref="SchoolException">No credit is left.</exception>
    public async Task<T> SpendAsync<T>(string teacherId, Func<Task<T>> work, CancellationToken ct)
    {
        // Asked now: the visitor can erase their trial before the answer comes.
        var isDemo = await db.DemoTrials.AnyAsync(t => t.UserId == teacherId, ct);
        if ((await BalanceAsync(teacherId, ct)).Remaining == 0)
        {
            throw SchoolException.Conflict(isDemo
                ? "L'aide automatique prévue pour les essais est épuisée. Vous pouvez continuer sans elle."
                : "Les crédits IA de la semaine sont épuisés. Ils reviennent lundi, et l'administrateur peut en attribuer d'autres.");
        }

        try
        {
            return await work();
        }
        finally
        {
            await ChargeAsync(teacherId, isDemo);
        }
    }

    /// <summary>Adds credits to the current week of an account.</summary>
    public async Task GrantAsync(string teacherId, int credits, CancellationToken ct)
    {
        if (!await db.Users.AnyAsync(u => u.Id == teacherId, ct)) throw SchoolException.NotFound();
        db.CreditGrants.Add(new() { TeacherId = teacherId, WeekStart = CurrentWeek(), Credits = credits, CreatedUtc = clock.GetUtcNow().UtcDateTime });
        await db.SaveChangesAsync(ct);
    }

    private async Task ChargeAsync(string teacherId, bool isDemo)
    {
        var cost = meter.Take();
        if (cost == 0) return;
        // Not cancelled with the request: the calls are billed whatever happens next, even if the account was deleted meanwhile.
        var teacher = await db.Users.Where(u => u.Id == teacherId).Select(u => new { u.Id, u.SchoolId }).SingleOrDefaultAsync(CancellationToken.None);
        db.AiCharges.Add(new()
        {
            TeacherId = teacher?.Id,
            WeekStart = CurrentWeek(),
            IsFromCommonBudget = !isDemo && teacher?.SchoolId is null,
            IsFromDemoBudget = isDemo,
            MicroEuros = cost,
            CreatedUtc = clock.GetUtcNow().UtcDateTime
        });
        await db.SaveChangesAsync(CancellationToken.None);
    }

    /// <summary>What the teachers without a school can still spend together this week.</summary>
    private async Task<int> CommonCreditsAsync(DateOnly week, CancellationToken ct)
    {
        var spent = await db.AiCharges.Where(c => c.WeekStart == week && c.IsFromCommonBudget).SumAsync(c => c.MicroEuros, ct);
        return Left(ToCredits(options.Value.CommonBudgetWithoutSchoolInEuros), spent);
    }

    private CreditsDto ToBalance(long spentMicroEuros, int granted, DateOnly week)
    {
        var total = ToCredits(options.Value.WeeklyBudgetInEuros) + granted;
        return new(Left(total, spentMicroEuros), total, week.AddDays(7), InSchool: null);
    }

    /// <summary>Credits added by an administrator can be spent even when the common budget is used up.</summary>
    private CreditsDto ToBalanceWithoutSchool(long spentMicroEuros, int granted, int common, DateOnly week)
    {
        var total = ToCredits(options.Value.WeeklyBudgetWithoutSchoolInEuros) + granted;
        var left = Left(total, spentMicroEuros);
        return new(Math.Min(left, Math.Max(common, granted)), total, week.AddDays(7), ToCredits(options.Value.WeeklyBudgetInEuros));
    }

    private CreditsDto ToDemoBalance(long spentMicroEuros, int common, DateOnly week)
    {
        var total = ToCredits(options.Value.DemoBudgetInEuros);
        return new(Math.Min(Left(total, spentMicroEuros), common), total, week.AddDays(7), InSchool: null);
    }

    private int ToCredits(decimal euros) => (int)(euros / options.Value.EurosPerCredit);

    /// <summary>A credit started is a credit used, so that nothing left to spend shows as zero.</summary>
    private int Left(int total, long spentMicroEuros) =>
        Math.Max(0, total - (int)Math.Ceiling(spentMicroEuros / (options.Value.EurosPerCredit * MicroEurosPerEuro)));

    /// <summary>The Monday of this week.</summary>
    private DateOnly CurrentWeek()
    {
        var today = SchoolCalendar.Today(clock);
        return today.AddDays(-(((int)today.DayOfWeek + 6) % 7));
    }
}
