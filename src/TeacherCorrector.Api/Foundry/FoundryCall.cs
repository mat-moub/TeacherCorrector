namespace TeacherCorrector.Api.Foundry;

/// <summary>What every call to the Azure resource shares: a time limit, and the errors that mean there is no answer.</summary>
public static class FoundryCall
{
    /// <summary>Gives up after some seconds, or as soon as the request itself is cancelled.</summary>
    public static async Task<T> LimitAsync<T>(Func<CancellationToken, Task<T>> call, int seconds, CancellationToken ct)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(ct);
        limit.CancelAfter(TimeSpan.FromSeconds(seconds));
        return await call(limit.Token);
    }

    /// <summary>Whether a call was refused, failed or took too long. A request cancelled by its user is none of these.</summary>
    public static bool IsUnanswered(Exception e, CancellationToken ct) =>
        !ct.IsCancellationRequested && e is HttpRequestException or OperationCanceledException;
}
