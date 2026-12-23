using Microsoft.EntityFrameworkCore;

namespace TeacherCorrector.Api.Data;

public static class DatabaseTransaction
{
    /// <summary>
    /// Saves several changes together, or none of them. SQL Server can ask to start again when two people write at the same
    /// moment: <paramref name="work"/> then runs anew, so that it loads itself everything it changes.
    /// </summary>
    public static Task InTransactionAsync(this AppDbContext db, Func<Task> work, CancellationToken ct) =>
        db.Database.CreateExecutionStrategy().ExecuteAsync(
            async token =>
            {
                db.ChangeTracker.Clear();
                await using var transaction = await db.Database.BeginTransactionAsync(token);
                await work();
                await transaction.CommitAsync(token);
            },
            ct);
}
