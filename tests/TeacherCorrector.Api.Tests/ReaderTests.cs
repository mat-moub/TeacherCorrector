using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using TeacherCorrector.Api.Foundry;
using TeacherCorrector.Api.Reading;

namespace TeacherCorrector.Api.Tests;

/// <summary>The two real readers, in front of made-up Azure answers.</summary>
public sealed class ReaderTests
{
    private static readonly PagePhoto Photo = new(SchoolRequests.Jpeg, "image/jpeg");
    private static readonly IOptions<FoundryOptions> Options = Microsoft.Extensions.Options.Options.Create(new FoundryOptions { Endpoint = "https://reading.test", ApiKey = "test-key" });

    [Fact]
    public async Task DocumentIntelligence_ReadsASidewaysPage_ThenDeletesTheResult()
    {
        // The photo is turned by 90 degrees: the line goes down the image.
        using var azure = new FakeAzure("""
            {"status":"succeeded","analyzeResult":{"pages":[{"angle":90,"words":[
              {"content":"dort","polygon":[60,200,60,280,20,280,20,200]},
              {"content":"Le","polygon":[60,0,60,40,20,40,20,0]},
              {"content":"chat","polygon":[60,80,60,160,20,160,20,80]}]}]}}
            """);
        using var http = azure.Client();

        var lines = await new DocumentIntelligenceReader(http, Options, NullLogger<DocumentIntelligenceReader>.Instance).ReadAsync(Photo, CancellationToken.None);

        Assert.Equal(["Le", "chat", "dort"], Assert.Single(lines));
        Assert.Equal($"DELETE {FakeAzure.Result}", azure.Requests[^1]);
    }

    [Fact]
    public async Task DocumentIntelligence_WhenTheAnalysisFails_Throws_AndDeletesTheResult()
    {
        using var azure = new FakeAzure("""{"status":"failed"}""");
        using var http = azure.Client();
        var reader = new DocumentIntelligenceReader(http, Options, NullLogger<DocumentIntelligenceReader>.Instance);
        await Assert.ThrowsAsync<HttpRequestException>(() => reader.ReadAsync(Photo, CancellationToken.None));
        Assert.Equal($"DELETE {FakeAzure.Result}", azure.Requests[^1]);
    }

    [Fact]
    public async Task Mistral_Answer_LosesItsMarkdownMarks()
    {
        using var azure = new FakeAzure("""{"pages":[{"markdown":"# Dictée\n\n| **Le** | chat |\n| --- | --- |\n\ndort."}]}""");
        using var http = azure.Client();
        var lines = await new MistralReader(http, Options).ReadAsync(Photo, CancellationToken.None);
        Assert.Equal(["Dictée", "Le chat", "dort."], lines.Select(l => string.Join(' ', l)));
    }

    [Fact]
    public async Task Mistral_Question_AnnouncesItsLength()
    {
        using var azure = new FakeAzure("""{"pages":[]}""");
        using var http = azure.Client();
        await new MistralReader(http, Options).ReadAsync(Photo, CancellationToken.None);
        Assert.False(azure.SentInChunks);
    }

    [Fact]
    public async Task Mistral_OverItsQuota_Throws()
    {
        using var azure = new FakeAzure("{}", HttpStatusCode.TooManyRequests);
        using var http = azure.Client();
        await Assert.ThrowsAsync<HttpRequestException>(() => new MistralReader(http, Options).ReadAsync(Photo, CancellationToken.None));
    }
}
