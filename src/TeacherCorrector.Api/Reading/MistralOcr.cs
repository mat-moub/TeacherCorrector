using System.Net.Http.Headers;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using TeacherCorrector.Api.Credits;
using TeacherCorrector.Api.Foundry;

namespace TeacherCorrector.Api.Reading;

/// <summary>Calls Mistral OCR.</summary>
public sealed class MistralOcr(HttpClient http, IOptions<FoundryOptions> options, AiMeter meter)
{
    private static readonly Uri Address = new("/providers/mistral/azure/ocr", UriKind.Relative);

    /// <summary>The lines of the page as it writes them: in Markdown, with the calculations in LaTeX.</summary>
    public async Task<IReadOnlyList<string>> ReadLinesAsync(PagePhoto photo, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, Address);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", options.Value.ApiKey);
        request.Content = new PhotoJsonContent(photo, address => new Question(options.Value.OcrModel, new("image_url", address)));
        using var response = await http.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
        meter.AddMistralPage();
        var answer = await response.Content.ReadFromJsonAsync<Answer>(ct) ?? throw new HttpRequestException("Mistral OCR returned an empty answer.");
        return [.. answer.Pages.SelectMany(p => p.Markdown.Split('\n'))];
    }

    private sealed record Question([property: JsonPropertyName("model")] string Model, [property: JsonPropertyName("document")] Document Document);

    private sealed record Document([property: JsonPropertyName("type")] string Type, [property: JsonPropertyName("image_url")] string ImageUrl);

    private sealed record Answer(IReadOnlyList<Page> Pages);

    private sealed record Page(string Markdown);
}
