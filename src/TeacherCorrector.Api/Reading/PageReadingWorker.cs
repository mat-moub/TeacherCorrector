using Microsoft.Extensions.Options;
using TeacherCorrector.Api.Foundry;

namespace TeacherCorrector.Api.Reading;

/// <summary>Reads the waiting pages one after the other while the application runs.</summary>
public sealed class PageReadingWorker(IServiceScopeFactory scopes, IOptions<FoundryOptions> options, ILogger<PageReadingWorker> logger) : BackgroundService
{
    private static readonly TimeSpan IdleDelay = TimeSpan.FromSeconds(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.IsConfigured)
        {
            logger.LogWarning("The copies are not read: set OpenAI:Endpoint and OpenAI:ApiKey, then restart");
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            if (!await ReadNextAsync(stoppingToken)) await Task.Delay(IdleDelay, stoppingToken);
        }
    }

    private async Task<bool> ReadNextAsync(CancellationToken ct)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            return await scope.ServiceProvider.GetRequiredService<PageReadingQueue>().ReadNextAsync(ct);
        }
        catch (Exception e) when (!ct.IsCancellationRequested)
        {
            // Left alone, the exception would stop the whole application: the database may only be away for a moment.
            logger.LogError(e, "The pages waiting to be read could not be reached");
            return false;
        }
    }
}
