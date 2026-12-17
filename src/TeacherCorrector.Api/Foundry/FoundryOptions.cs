namespace TeacherCorrector.Api.Foundry;

/// <summary>The "OpenAI" section: the Foundry resource that hosts the readers and the chat model, with a single address and key.</summary>
public sealed class FoundryOptions
{
    /// <summary>The address of the models. Only its host is used.</summary>
    public string Endpoint { get; set; } = "";

    /// <summary>Empty while the resource is not set up: the application works without reading or classifying.</summary>
    public string ApiKey { get; set; } = "";

    /// <summary>The name of the Mistral OCR deployment.</summary>
    public string OcrModel { get; set; } = "mistral-ocr-4-0";

    /// <summary>The name of the deployment that classifies the mistakes.</summary>
    public string ChatModel { get; set; } = "gpt-6-luna";
    public int ReadingTimeoutSeconds { get; set; } = 60;
    public int ChatTimeoutSeconds { get; set; } = 60;
    public bool IsConfigured => Endpoint.Length > 0 && ApiKey.Length > 0;

    public bool HasValidEndpoint => Endpoint.Length == 0
        || (Uri.TryCreate(Endpoint, UriKind.Absolute, out var address) && address.Scheme == Uri.UriSchemeHttps);
}
