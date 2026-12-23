using System.Net.Http.Headers;
using Microsoft.Extensions.Options;
using TeacherCorrector.Api.Credits;
using TeacherCorrector.Api.Foundry;

namespace TeacherCorrector.Api.Reading;

/// <summary>The main reader, Azure Document Intelligence: the one that keeps most of the pupils' mistakes.</summary>
public sealed class DocumentIntelligenceReader(HttpClient http, IOptions<FoundryOptions> options, AiMeter meter,
    ILogger<DocumentIntelligenceReader> logger) : IPageReader
{
    private const string AnalyzePath = "/documentintelligence/documentModels/prebuilt-read:analyze?api-version=2024-11-30&locale=fr";
    private static readonly TimeSpan PollingInterval = TimeSpan.FromSeconds(1);

    public async Task<IReadOnlyList<IReadOnlyList<SeenWord>>> ReadAsync(PagePhoto photo, CancellationToken ct)
    {
        var result = await StartAsync(photo, ct);
        // Billed as soon as the analysis is accepted.
        meter.AddDocumentIntelligencePage();
        try
        {
            var analysis = await WaitAsync(result, ct);
            await using var content = photo.Open();
            var stored = await StoredPhoto.ReadAsync(content, ct);
            return [.. analysis.Pages.SelectMany(p => LineAssembler.Assemble([.. p.Words.Select(w => TurnUpright(w, p, stored))]))];
        }
        finally
        {
            await ForgetAsync(result);
        }
    }

    private async Task<Uri> StartAsync(PagePhoto photo, CancellationToken ct)
    {
        using var content = new StreamContent(photo.Open());
        content.Headers.ContentType = new MediaTypeHeaderValue(photo.ContentType);
        using var response = await SendAsync(HttpMethod.Post, new Uri(AnalyzePath, UriKind.Relative), content, ct);
        response.EnsureSuccessStatusCode();
        return response.Headers.TryGetValues("Operation-Location", out var location)
            ? new Uri(location.First())
            : throw new HttpRequestException("Document Intelligence did not return the address of the result.");
    }

    private async Task<Analysis> WaitAsync(Uri result, CancellationToken ct)
    {
        while (true)
        {
            using var response = await SendAsync(HttpMethod.Get, result, null, ct);
            response.EnsureSuccessStatusCode();
            var operation = await response.Content.ReadFromJsonAsync<Operation>(ct);
            switch (operation?.Status)
            {
                case "succeeded" when operation.AnalyzeResult is { } analysis: return analysis;
                case "running" or "notStarted": await Task.Delay(PollingInterval, ct); break;
                default: throw new HttpRequestException($"Document Intelligence ended with the status '{operation?.Status}'.");
            }
        }
    }

    /// <summary>
    /// Azure keeps the text it read for a day: pupils' data that nobody needs there any more. Not cancelled with the
    /// reading, and a failure only delays the deletion, so it does not spoil the reading.
    /// </summary>
    private async Task ForgetAsync(Uri result)
    {
        try
        {
            using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            using var response = await SendAsync(HttpMethod.Delete, result, null, limit.Token);
            response.EnsureSuccessStatusCode();
        }
        catch (Exception e) when (e is HttpRequestException or OperationCanceledException)
        {
            logger.LogWarning(e, "A reading could not be deleted from Document Intelligence, which will do it within a day");
        }
    }

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, Uri address, HttpContent? content, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(method, address) { Content = content };
        request.Headers.Add("Ocp-Apim-Subscription-Key", options.Value.ApiKey);
        return await http.SendAsync(request, ct);
    }

    /// <summary>Turns the page upright: a photo taken sideways keeps its coordinates and gives its angle.</summary>
    private static UprightWord TurnUpright(Word word, Page page, StoredPhoto stored)
    {
        var (sin, cos) = Math.SinCos(-page.Angle * Math.PI / 180);
        var corners = word.Corners.Select(p => (X: (p.X * cos) - (p.Y * sin), Y: (p.X * sin) + (p.Y * cos))).ToList();
        var (top, bottom) = (corners.Min(c => c.Y), corners.Max(c => c.Y));
        return new(new(word.Content, FindPlace(word, page, stored)), corners.Min(c => c.X), corners.Max(c => c.X), (top + bottom) / 2, bottom - top);
    }

    private static WordPlace? FindPlace(Word word, Page page, StoredPhoto stored)
    {
        if (page.Width <= 0 || page.Height <= 0) return null;
        var corners = word.Corners.Select(p => (X: p.X / page.Width, Y: p.Y / page.Height));
        for (var turn = 0; turn < TurnsLeft(page, stored); turn++) corners = corners.Select(p => (X: 1 - p.Y, Y: p.X));
        return WordPlace.Around([.. corners]);
    }

    /// <summary>
    /// The turns between the page as Azure measured it and the photo as a browser shows it. Azure does not document
    /// whether it follows the note left by the phone, so its answer tells: by the shape of the page, or, after a half turn
    /// that keeps the shape, by a text found upside down.
    /// </summary>
    private static int TurnsLeft(Page page, StoredPhoto stored)
    {
        var isAsStored = stored.QuarterTurns == 2 ? Math.Abs(page.Angle) > 90 : page.Width > page.Height == stored.IsWide;
        return isAsStored ? stored.QuarterTurns : 0;
    }

    private sealed record Operation(string Status, Analysis? AnalyzeResult);

    private sealed record Analysis(IReadOnlyList<Page> Pages);

    private sealed record Page(double Angle, double Width, double Height, IReadOnlyList<Word> Words);

    /// <param name="Polygon">The four corners, as x and y in turn.</param>
    private sealed record Word(string Content, double[] Polygon)
    {
        public IEnumerable<(double X, double Y)> Corners => Polygon.Chunk(2).Select(p => (p[0], p[1]));
    }
}
