namespace TeacherCorrector.Api.Demo;

/// <summary>Erases the trials that are over, when the application starts and then regularly.</summary>
public sealed class DemoCleaningWorker(IServiceScopeFactory scopes, ILogger<DemoCleaningWorker> logger) : BackgroundService
{
    private static readonly TimeSpan Period = TimeSpan.FromMinutes(10);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await CleanAsync(stoppingToken);
            await Task.Delay(Period, stoppingToken);
        }
    }

    private async Task CleanAsync(CancellationToken ct)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<DemoCleaner>().DeleteEndedAsync(ct);
        }
        catch (Exception e) when (!ct.IsCancellationRequested)
        {
            // Left alone, the exception would stop the whole application: the database may only be away for a moment.
            logger.LogError(e, "The trials that are over could not be reached");
        }
    }
}
