using Microsoft.Extensions.Options;
using TeacherCorrector.Api.Foundry;

namespace TeacherCorrector.Api.Reading;

/// <summary>Reads a page of maths with two readers, and points out the numbers and signs to check.</summary>
public sealed class MathsPageReader(IMathsReader mainReader, [FromKeyedServices(ReaderRole.MathsSecond)] IPageReader secondReader, IOptions<FoundryOptions> options)
    : IAssignmentReader
{
    public async Task<PageContent> ReadAsync(PagePhoto photo, CancellationToken ct)
    {
        var (page, seen) = await FoundryCall.LimitAsync(limit => ReadTwiceAsync(photo, limit), options.Value.ReadingTimeoutSeconds, ct);
        return new(MathsComparison.Compare(page.Lines, seen), page.Name);
    }

    private async Task<(MathsPage Page, IReadOnlyList<IReadOnlyList<SeenWord>> Seen)> ReadTwiceAsync(PagePhoto photo, CancellationToken ct)
    {
        var (main, second) = (mainReader.ReadAsync(photo, ct), secondReader.ReadAsync(photo, ct));
        await Task.WhenAll(main, second);
        return (await main, await second);
    }
}
