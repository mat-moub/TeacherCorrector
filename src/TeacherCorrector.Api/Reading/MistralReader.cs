using System.Net.Http.Headers;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using TeacherCorrector.Api.Credits;
using TeacherCorrector.Api.Foundry;

namespace TeacherCorrector.Api.Reading;

/// <summary>The second reader, Mistral OCR. It corrects more mistakes than the main one: it only serves to raise doubts.</summary>
public sealed class MistralReader(HttpClient http, IOptions<FoundryOptions> options, AiMeter meter) : IPageReader
{
    private static readonly Uri Address = new("/providers/mistral/azure/ocr", UriKind.Relative);

    public async Task<IReadOnlyList<IReadOnlyList<SeenWord>>> ReadAsync(PagePhoto photo, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, Address);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", options.Value.ApiKey);
        request.Content = JsonContent.Create(new Question(options.Value.OcrModel,
            new("image_url", photo.DataUrl)));

        // Gives the request its length: Azure answers 400 to a body sent in chunks.
        await request.Content.LoadIntoBufferAsync(ct);
        using var response = await http.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
        meter.AddMistralPage();
        var answer = await response.Content.ReadFromJsonAsync<Answer>(ct) ?? throw new HttpRequestException("Mistral OCR returned an empty answer.");
        return [.. answer.Pages.SelectMany(p => p.Markdown.Split('\n')).Select(Words).Where(words => words.Count > 0)];
    }

    /// <summary>The words of a line, without the Markdown marks around them (titles, lists, tables).</summary>
    private static List<SeenWord> Words(string line) =>
        [.. line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Select(w => w.Trim('#', '*', '|', '$')).Where(w => w.Any(char.IsLetterOrDigit)).Select(w => new SeenWord(w))];

    private sealed record Question([property: JsonPropertyName("model")] string Model, [property: JsonPropertyName("document")] Document Document);

    private sealed record Document([property: JsonPropertyName("type")] string Type, [property: JsonPropertyName("image_url")] string ImageUrl);

    private sealed record Answer(IReadOnlyList<Page> Pages);

    private sealed record Page(string Markdown);
}
