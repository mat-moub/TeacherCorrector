using TeacherCorrector.Api.Foundry;

namespace TeacherCorrector.Api.Reading;

/// <summary>
/// The second reader of maths, Mistral OCR: it corrects little, but takes a 1 for a 7. It serves to raise doubts, and to
/// tell where each number is, with the help of Document Intelligence: alone, it only gives the place of a line, or of the whole page.
/// </summary>
public sealed partial class MathsOcrReader(MistralOcr ocr, [FromKeyedServices(ReaderRole.Main)] IPageReader wordFinder, ILogger<MathsOcrReader> logger) : IPageReader
{
    /// <summary>Less than the time given to the whole reading, which can do without the exact places.</summary>
    private const int FindingTimeoutSeconds = 30;

    public async Task<IReadOnlyList<IReadOnlyList<SeenWord>>> ReadAsync(PagePhoto photo, CancellationToken ct)
    {
        var (reading, finding) = (ocr.ReadBlocksAsync(photo, ct), FindRowsAsync(photo, ct));
        await Task.WhenAll(reading, finding);
        var (blocks, rows) = (await reading, await finding);
        return [.. blocks.SelectMany(block => Place(block, rows)).Where(parts => parts.Count > 0)];
    }

    private static IEnumerable<List<SeenWord>> Place(OcrBlock block, IReadOnlyList<IReadOnlyList<SeenWord>> rows)
    {
        List<IReadOnlyList<string>> lines = [.. block.Lines.Select(MathsText.Split).Where(parts => parts.Count > 0)];
        return lines.Zip(MathsLinePlaces.Find([.. lines.Select(parts => string.Concat(parts))], block.Place, rows), Place);
    }

    private static List<SeenWord> Place(IReadOnlyList<string> parts, PlacedLine? line)
    {
        if (line is null) return [.. parts.Select(part => new SeenWord(part))];
        return [.. parts.Zip(MathsPartPlaces.Find(parts, line), (part, place) => new SeenWord(part, place))];
    }

    /// <summary>Without an answer, the places are only less exact: that is no reason to give up the reading.</summary>
    private async Task<IReadOnlyList<IReadOnlyList<SeenWord>>> FindRowsAsync(PagePhoto photo, CancellationToken ct)
    {
        try
        {
            return await FoundryCall.LimitAsync(limit => wordFinder.ReadAsync(photo, limit), FindingTimeoutSeconds, ct);
        }
        catch (Exception e) when (FoundryCall.IsUnanswered(e, ct))
        {
            LogNotPlaced(e.GetType().Name, (e as HttpRequestException)?.StatusCode);
            return [];
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The numbers of a page were placed without the words seen on it: {Error} ({Status})")]
    private partial void LogNotPlaced(string error, System.Net.HttpStatusCode? status);
}
