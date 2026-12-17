using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using TeacherCorrector.Api.Data;
using TeacherCorrector.Api.Services;

namespace TeacherCorrector.Api.Grading;

/// <summary>
/// Protects the approved scores: what they rest on cannot change until the teacher reopens them. The caller has already
/// checked the access to the copies.
/// </summary>
public sealed class GradingLock(AppDbContext db)
{
    public async Task CheckAsync(Expression<Func<CopyGrading, bool>> affected, CancellationToken ct)
    {
        if (await db.CopyGradings.Where(affected).AnyAsync(g => g.IsApproved, ct)) throw Refusal();
    }

    /// <summary>Removes, at the next save, the gradings of a text that changes.</summary>
    public async Task RemoveAsync(Expression<Func<CopyGrading, bool>> affected, CancellationToken ct)
    {
        var gradings = await db.CopyGradings.Where(affected).ToListAsync(ct);
        if (gradings.Exists(g => g.IsApproved)) throw Refusal();
        db.CopyGradings.RemoveRange(gradings);
    }

    private static SchoolException Refusal() =>
        SchoolException.Conflict("Une note validée dépend de ce que vous changez. Ouvrez la correction concernée et choisissez « Modifier la note ».");
}
