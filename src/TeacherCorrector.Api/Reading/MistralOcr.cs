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

    public async Task<IReadOnlyList<OcrBlock>> ReadBlocksAsync(PagePhoto photo, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, Address);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", options.Value.ApiKey);
        request.Content = new PhotoJsonContent(photo, address => new Question(options.Value.OcrModel, new("image_url", address)));
        using var response = await http.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
        meter.AddMistralPage();
        var answer = await response.Content.ReadFromJsonAsync<Answer>(ct) ?? throw new HttpRequestException("Mistral OCR returned an empty answer.");
        await using var content = photo.Open();
        var stored = await StoredPhoto.ReadAsync(content, ct);
        return [.. answer.Pages.SelectMany(page => PlaceBlocks(page, stored))];
    }

    /// <summary>The text of a page comes whole, then again cut into blocks that have a place. Without them, the page is a single block.</summary>
    private static IReadOnlyList<OcrBlock> PlaceBlocks(Page page, StoredPhoto stored)
    {
        var lines = Lines(page.Markdown);
        List<OcrBlock> blocks = [];
        if (page is { Blocks: { } cut, Dimensions: { Width: > 0, Height: > 0 } size })
            blocks = [.. cut.Select(block => new OcrBlock(Lines(block.Content), FindPlace(block, size, stored))).Where(block => block.Lines.Count > 0)];
        return blocks.SelectMany(block => block.Lines).SequenceEqual(lines) ? blocks : [new(lines, WordPlace.WholePhoto)];
    }

    private static List<string> Lines(string text) => [.. text.Split('\n').Where(line => !string.IsNullOrWhiteSpace(line))];

    /// <summary>Mistral does not follow the note left by the phone: its places are those of the photo as it is stored.</summary>
    private static WordPlace FindPlace(Block block, Size size, StoredPhoto stored) =>
        WordPlace.Around([(block.Left / size.Width, block.Top / size.Height), (block.Right / size.Width, block.Bottom / size.Height)]).Turn(stored.QuarterTurns);

    private sealed record Question([property: JsonPropertyName("model")] string Model, [property: JsonPropertyName("document")] Document Document);

    private sealed record Document([property: JsonPropertyName("type")] string Type, [property: JsonPropertyName("image_url")] string ImageUrl);

    private sealed record Answer(IReadOnlyList<Page> Pages);

    private sealed record Page(string Markdown, Size? Dimensions, IReadOnlyList<Block>? Blocks);

    private sealed record Size(double Width, double Height);

    private sealed record Block(string Content,
        [property: JsonPropertyName("top_left_x")] double Left, [property: JsonPropertyName("top_left_y")] double Top,
        [property: JsonPropertyName("bottom_right_x")] double Right, [property: JsonPropertyName("bottom_right_y")] double Bottom);
}
