using System.Net.Http.Headers;
using Microsoft.Extensions.Options;
using TeacherCorrector.Api.Foundry;

namespace TeacherCorrector.Api.Reading;

/// <summary>The main reader, Azure Document Intelligence: the one that keeps most of the pupils' mistakes.</summary>
public sealed class DocumentIntelligenceReader(HttpClient http, IOptions<FoundryOptions> options, ILogger<DocumentIntelligenceReader> logger) : IPageReader
{
    private const string AnalyzePath = "/documentintelligence/documentModels/prebuilt-read:analyze?api-version=2024-11-30&locale=fr";
    private static readonly TimeSpan PollingInterval = TimeSpan.FromSeconds(1);

    public async Task<IReadOnlyList<IReadOnlyList<string>>> ReadAsync(PagePhoto photo, CancellationToken ct)
    {
        var result = await StartAsync(photo, ct);
        try
        {
            var analysis = await WaitAsync(result, ct);
            return [.. analysis.Pages.SelectMany(p => LineAssembler.Assemble([.. p.Words.Select(w => Place(w, p.Angle))]))];
        }
        finally
        {
            await ForgetAsync(result);
        }
    }

    private async Task<Uri> StartAsync(PagePhoto photo, CancellationToken ct)
    {
        using var content = new ByteArrayContent(photo.Content);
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
    private static PlacedWord Place(Word word, double angle)
    {
        var (sin, cos) = Math.SinCos(-angle * Math.PI / 180);
        var corners = word.Polygon.Chunk(2).Select(p => (X: (p[0] * cos) - (p[1] * sin), Y: (p[0] * sin) + (p[1] * cos))).ToList();
        var (top, bottom) = (corners.Min(c => c.Y), corners.Max(c => c.Y));
        return new(word.Content, corners.Min(c => c.X), corners.Max(c => c.X), (top + bottom) / 2, bottom - top);
    }

    private sealed record Operation(string Status, Analysis? AnalyzeResult);

    private sealed record Analysis(IReadOnlyList<Page> Pages);

    private sealed record Page(double Angle, IReadOnlyList<Word> Words);

    /// <param name="Polygon">The four corners, as x and y in turn.</param>
    private sealed record Word(string Content, double[] Polygon);
}
