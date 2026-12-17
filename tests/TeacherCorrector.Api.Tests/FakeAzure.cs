using System.Net;
using System.Text;

namespace TeacherCorrector.Api.Tests;

/// <summary>Gives the same made-up answer to every request.</summary>
internal sealed class FakeAzure(string answer, HttpStatusCode status = HttpStatusCode.OK) : HttpMessageHandler
{
    public const string Result = "https://reading.test/results/1";

    public List<string> Requests { get; } = [];

    /// <summary>The last body received.</summary>
    public string Body { get; private set; } = "";

    /// <summary>Without a length, .NET sends the body in chunks, which Azure refuses for Mistral.</summary>
    public bool SentInChunks { get; private set; }

    public HttpClient Client() => new(this, disposeHandler: false) { BaseAddress = new Uri("https://reading.test") };

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests.Add($"{request.Method} {request.RequestUri}");
        SentInChunks |= request.Content is { Headers.ContentLength: null };
        var response = new HttpResponseMessage(status) { Content = new StringContent(answer, Encoding.UTF8, "application/json") };
        response.Headers.Add("Operation-Location", Result);
        if (request.Content is not null) Body = await request.Content.ReadAsStringAsync(cancellationToken);
        return response;
    }
}
