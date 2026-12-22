using Microsoft.Extensions.Options;

namespace TeacherCorrector.Api.Foundry;

public static class FoundrySetup
{
    /// <summary>The Microsoft Foundry resource, shared by the readers and the chat model.</summary>
    public static IServiceCollection AddFoundry(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<FoundryOptions>()
            .Bind(configuration.GetSection("OpenAI"))
            .Validate(o => o.HasValidEndpoint, "OpenAI:Endpoint must be an https address.")
            .Validate(o => !string.IsNullOrWhiteSpace(o.OcrModel), "OpenAI:OcrModel is required.")
            .Validate(o => !string.IsNullOrWhiteSpace(o.ChatModel), "OpenAI:ChatModel is required.")
            .Validate(o => o.ReadingTimeoutSeconds is >= 10 and <= 300, "OpenAI:ReadingTimeoutSeconds must be between 10 and 300.")
            .Validate(o => o.ChatTimeoutSeconds is >= 5 and <= 300, "OpenAI:ChatTimeoutSeconds must be between 5 and 300.")
            .ValidateOnStart();
        services.AddFoundryClient<ChatModel>();
        return services;
    }

    /// <summary>A class that calls the resource with its own client. Callers limit the duration of their requests.</summary>
    public static IServiceCollection AddFoundryClient<TClient>(this IServiceCollection services)
        where TClient : class
    {
        services.AddHttpClient<TClient>((provider, http) =>
        {
            var endpoint = provider.GetRequiredService<IOptions<FoundryOptions>>().Value.Endpoint;
            if (endpoint.Length > 0) http.BaseAddress = new Uri(new Uri(endpoint).GetLeftPart(UriPartial.Authority));
            http.Timeout = Timeout.InfiniteTimeSpan;
        });
        return services;
    }
}
