using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using TeacherCorrector.Api.Credits;

namespace TeacherCorrector.Api.Foundry;

/// <summary>A question to the chat model, whose answer follows a JSON schema.</summary>
/// <param name="Name">The name of the answer, for the model.</param>
/// <param name="ImageUrl">A photo to look at, as a data address.</param>
public sealed record ChatQuestion(string Name, string Instructions, string Input, object Schema, string? ImageUrl = null);

/// <summary>Calls the chat model. Nothing is kept by the service, and its answers never reach an error message.</summary>
public sealed class ChatModel(HttpClient http, IOptions<FoundryOptions> options, AiMeter meter)
{
    private static readonly Uri Address = new("/openai/v1/responses", UriKind.Relative);

    /// <summary>Also for the questions, so that both sides write the same names.</summary>
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter(allowIntegerValues: false) } };

    /// <exception cref="HttpRequestException">The model did not give a usable answer.</exception>
    public async Task<T> AskAsync<T>(ChatQuestion question, CancellationToken ct)
        where T : class
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, Address);
        request.Headers.Add("api-key", options.Value.ApiKey);
        request.Content = JsonContent.Create(new
        {
            model = options.Value.ChatModel,
            store = false,
            reasoning = new { effort = "low" },
            instructions = question.Instructions,
            input = new[] { new { role = "user", content = Parts(question) } },
            text = new { format = new { type = "json_schema", name = question.Name, strict = true, schema = question.Schema } }
        });

        // Gives the request its length, as for the readers.
        await request.Content.LoadIntoBufferAsync(ct);
        using var response = await http.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
        try
        {
            var reply = await response.Content.ReadFromJsonAsync<Reply>(ct);
            // Billed even when the answer cannot be used.
            if (reply?.Usage is { } usage) meter.AddChat(usage.InputTokens, usage.OutputTokens);
            var text = reply?.Output.SelectMany(o => o.Content ?? []).FirstOrDefault(c => c.Text is not null)?.Text;
            return JsonSerializer.Deserialize<T>(text ?? "", Json) ?? throw new JsonException();
        }
        catch (JsonException)
        {
            // The message of the exception could quote the copy: it is not kept.
            throw new HttpRequestException("The chat model returned an unusable answer.");
        }
    }

    private static List<object> Parts(ChatQuestion question)
    {
        var parts = new List<object> { new { type = "input_text", text = question.Input } };
        if (question.ImageUrl is not null) parts.Add(new { type = "input_image", image_url = question.ImageUrl, detail = "high" });
        return parts;
    }

    private sealed record Reply(IReadOnlyList<Output> Output, Usage? Usage);

    private sealed record Usage([property: JsonPropertyName("input_tokens")] int InputTokens, [property: JsonPropertyName("output_tokens")] int OutputTokens);

    private sealed record Output(IReadOnlyList<Content>? Content);

    private sealed record Content(string? Text);
}
