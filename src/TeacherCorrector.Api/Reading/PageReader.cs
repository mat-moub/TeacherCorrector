using Microsoft.Extensions.Options;
using TeacherCorrector.Api.Foundry;

namespace TeacherCorrector.Api.Reading;

/// <summary>Reads a photo with two readers, and points out the words to check.</summary>
public sealed class PageReader(
    [FromKeyedServices(ReaderRole.Main)] IPageReader mainReader,
    [FromKeyedServices(ReaderRole.Second)] IPageReader secondReader,
    IOptions<FoundryOptions> options)
{
    public async Task<IReadOnlyList<IReadOnlyList<ReadWord>>> ReadAsync(PagePhoto photo, CancellationToken ct)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(ct);
        limit.CancelAfter(TimeSpan.FromSeconds(options.Value.ReadingTimeoutSeconds));
        var readings = await Task.WhenAll(mainReader.ReadAsync(photo, limit.Token), secondReader.ReadAsync(photo, limit.Token));
        return ReadingComparison.Compare(readings[0], readings[1]);
    }
}
