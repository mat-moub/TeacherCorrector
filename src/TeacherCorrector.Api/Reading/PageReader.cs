using Microsoft.Extensions.Options;
using TeacherCorrector.Api.Foundry;

namespace TeacherCorrector.Api.Reading;

/// <param name="Name">The pupil's name, when it was found on the page.</param>
public sealed record PageContent(IReadOnlyList<IReadOnlyList<ReadWord>> Lines, PupilName? Name);

/// <summary>Reads a photo with two readers, points out the words to check and sets aside those that are not the pupil's text.</summary>
public sealed partial class PageReader(
    [FromKeyedServices(ReaderRole.Main)] IPageReader mainReader,
    [FromKeyedServices(ReaderRole.Second)] IPageReader secondReader,
    IPageSorter sorter,
    IOptions<FoundryOptions> options,
    ILogger<PageReader> logger)
{
    public async Task<PageContent> ReadAsync(PagePhoto photo, CancellationToken ct)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(ct);
        limit.CancelAfter(TimeSpan.FromSeconds(options.Value.ReadingTimeoutSeconds));
        var readings = await Task.WhenAll(mainReader.ReadAsync(photo, limit.Token), secondReader.ReadAsync(photo, limit.Token));
        var lines = ReadingComparison.Compare(readings[0], readings[1]);
        return await SortAsync(photo, lines, ct);
    }

    /// <summary>Without an answer the whole page is kept: the teacher can still erase what is too much.</summary>
    private async Task<PageContent> SortAsync(PagePhoto photo, IReadOnlyList<IReadOnlyList<ReadWord>> lines, CancellationToken ct)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(ct);
        limit.CancelAfter(TimeSpan.FromSeconds(options.Value.ChatTimeoutSeconds));
        try
        {
            var parts = await sorter.SortAsync(photo, lines, limit.Token);
            var position = 0;
            return new([.. lines.Select(line => line.Select(w => w with { IsSetAside = parts.Outside.Contains(position++) }).ToList())], parts.Name);
        }
        catch (Exception e) when (!ct.IsCancellationRequested && e is HttpRequestException or OperationCanceledException)
        {
            LogNotSorted(e.GetType().Name, (e as HttpRequestException)?.StatusCode);
            return new(lines, null);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The words of a page were not sorted: {Error} ({Status})")]
    private partial void LogNotSorted(string error, System.Net.HttpStatusCode? status);
}
