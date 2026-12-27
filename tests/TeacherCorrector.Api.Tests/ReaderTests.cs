using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using TeacherCorrector.Api.Credits;
using TeacherCorrector.Api.Foundry;
using TeacherCorrector.Api.Reading;

namespace TeacherCorrector.Api.Tests;

/// <summary>The two real readers, in front of made-up Azure answers.</summary>
public sealed class ReaderTests
{
    private static readonly PagePhoto Photo = new(() => new MemoryStream(SchoolRequests.Jpeg), "image/jpeg");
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

        var lines = await new DocumentIntelligenceReader(http, Options, Meter(), NullLogger<DocumentIntelligenceReader>.Instance).ReadAsync(Photo, CancellationToken.None);

        Assert.Equal(["Le", "chat", "dort"], Assert.Single(lines).Select(w => w.Text));
        Assert.Equal($"DELETE {FakeAzure.Result}", azure.Requests[^1]);
    }

    /// <summary>One word, at the top left of the photo as the teacher sees it, for each way Azure may measure the page.</summary>
    [Theory]
    [InlineData(1, 0, 400, 200, "[40,20,120,20,120,40,40,40]")]
    [InlineData(6, -90, 200, 400, "[20,360,20,280,40,280,40,360]")]
    [InlineData(6, 0, 400, 200, "[40,20,120,20,120,40,40,40]")]
    [InlineData(8, 90, 200, 400, "[180,40,180,120,160,120,160,40]")]
    [InlineData(3, 180, 400, 200, "[360,180,280,180,280,160,360,160]")]
    [InlineData(3, 0, 400, 200, "[40,20,120,20,120,40,40,40]")]
    public async Task DocumentIntelligence_Word_IsPlacedOnThePhotoAsItIsShown(byte orientation, int angle, int width, int height, string polygon)
    {
        using var azure = new FakeAzure($$$"""
            {"status":"succeeded","analyzeResult":{"pages":[{"angle":{{{angle}}},"width":{{{width}}},"height":{{{height}}},"words":[{"content":"Le","polygon":{{{polygon}}}}]}]}}
            """);
        using var http = azure.Client();
        var isStoredSideways = orientation >= 5;
        var stored = Jpeg(orientation, isStoredSideways ? (200, 400) : (400, 200));
        var photo = new PagePhoto(() => new MemoryStream(stored), "image/jpeg");

        var lines = await new DocumentIntelligenceReader(http, Options, Meter(), NullLogger<DocumentIntelligenceReader>.Instance).ReadAsync(photo, CancellationToken.None);

        Assert.Equal(new WordPlace(0.1, 0.1, 0.2, 0.1), Assert.Single(Assert.Single(lines)).Place);
    }

    [Fact]
    public async Task StoredPhoto_CutAnywhere_IsStillRead()
    {
        var photo = Jpeg(6, (400, 200));
        Assert.Equal(new StoredPhoto(1, true), await ReadAsync(photo));
        for (var length = 0; length < photo.Length; length++) Assert.False((await ReadAsync(photo[..length])).IsWide);
    }

    [Fact]
    public async Task StoredPhoto_OtherSegments_AreSkipped()
    {
        var photo = Jpeg(6, (400, 200));
        byte[] comment = [0xFF, 0xFE, 0, 5, 0xFF, 0xC0, 0];
        Assert.Equal(new StoredPhoto(1, true), await ReadAsync([.. photo[..2], .. comment, .. photo[2..]]));
    }

    [Fact]
    public async Task DocumentIntelligence_WhenTheAnalysisFails_Throws_AndDeletesTheResult()
    {
        using var azure = new FakeAzure("""{"status":"failed"}""");
        using var http = azure.Client();
        var reader = new DocumentIntelligenceReader(http, Options, Meter(), NullLogger<DocumentIntelligenceReader>.Instance);
        await Assert.ThrowsAsync<HttpRequestException>(() => reader.ReadAsync(Photo, CancellationToken.None));
        Assert.Equal($"DELETE {FakeAzure.Result}", azure.Requests[^1]);
    }

    [Fact]
    public async Task Mistral_Answer_LosesItsMarkdownMarks()
    {
        using var azure = new FakeAzure("""{"pages":[{"markdown":"# Dictée\n\n| **Le** | chat |\n| --- | --- |\n\ndort."}]}""");
        using var http = azure.Client();
        var lines = await new MistralReader(new(http, Options, Meter())).ReadAsync(Photo, CancellationToken.None);
        Assert.Equal(["Dictée", "Le chat", "dort."], lines.Select(l => string.Join(' ', l.Select(w => w.Text))));
    }

    [Fact]
    public async Task Mistral_Question_AnnouncesItsLength()
    {
        using var azure = new FakeAzure("""{"pages":[]}""");
        using var http = azure.Client();
        await new MistralReader(new(http, Options, Meter())).ReadAsync(Photo, CancellationToken.None);
        Assert.False(azure.SentInChunks);
    }

    [Fact]
    public async Task Mistral_OverItsQuota_Throws()
    {
        using var azure = new FakeAzure("{}", HttpStatusCode.TooManyRequests);
        using var http = azure.Client();
        await Assert.ThrowsAsync<HttpRequestException>(() => new MistralReader(new(http, Options, Meter())).ReadAsync(Photo, CancellationToken.None));
    }

    [Fact]
    public async Task DocumentIntelligence_AnalysisAccepted_IsCounted_EvenWhenItFails()
    {
        using var azure = new FakeAzure("""{"status":"failed"}""");
        using var http = azure.Client();
        var meter = Meter();
        var reader = new DocumentIntelligenceReader(http, Options, meter, NullLogger<DocumentIntelligenceReader>.Instance);
        await Assert.ThrowsAsync<HttpRequestException>(() => reader.ReadAsync(Photo, CancellationToken.None));
        Assert.Equal(1500, meter.Take());
    }

    [Theory]
    [InlineData(HttpStatusCode.OK, 4000)]
    [InlineData(HttpStatusCode.TooManyRequests, 0)]
    public async Task Mistral_Page_IsCountedOnlyWhenRead(HttpStatusCode status, long microEuros)
    {
        using var azure = new FakeAzure("""{"pages":[]}""", status);
        using var http = azure.Client();
        var meter = Meter();
        await Record.ExceptionAsync(() => new MistralReader(new(http, Options, meter)).ReadAsync(Photo, CancellationToken.None));
        Assert.Equal(microEuros, meter.Take());
    }

    private static async Task<StoredPhoto> ReadAsync(byte[] photo)
    {
        using var content = new MemoryStream(photo);
        return await StoredPhoto.ReadAsync(content, CancellationToken.None);
    }

    private static AiMeter Meter() => new(Microsoft.Extensions.Options.Options.Create(new CreditOptions()));

    /// <summary>The start of a photo: the note on its orientation, in big-endian order, then its size.</summary>
    internal static byte[] Jpeg(byte orientation, (int Width, int Height) size) =>
    [
        0xFF, 0xD8,
        0xFF, 0xE1, 0, 34, .. "Exif\0\0MM\0*"u8, 0, 0, 0, 8, 0, 1, 0x01, 0x12, 0, 3, 0, 0, 0, 1, 0, orientation, 0, 0, 0, 0, 0, 0,
        0xFF, 0xC0, 0, 8, 8, (byte)(size.Height >> 8), (byte)size.Height, (byte)(size.Width >> 8), (byte)size.Width, 0,
    ];
}
