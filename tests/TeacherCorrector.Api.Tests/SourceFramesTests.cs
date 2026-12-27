using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;
using TeacherCorrector.Api.Credits;
using TeacherCorrector.Api.Foundry;
using TeacherCorrector.Api.Grading;
using TeacherCorrector.Api.Reading;

namespace TeacherCorrector.Api.Tests;

/// <summary>What is proposed to be read on the photo of a dictated text or of an answer key.</summary>
public sealed class SourceFramesTests
{
    private const string TextPath = "/api/reference-text/frames";
    private const string ExercisesPath = "/api/answer-key/frames";

    /// <summary>A newspaper: a piece of another article, a title, two columns whose first one has two paragraphs, and a signature.</summary>
    private static readonly WordPlace[] Page =
        [new(0.1, 0, 0.8, 0.1), new(0.3, 0.15, 0.4, 0.05), new(0.1, 0.25, 0.4, 0.2), new(0.12, 0.45, 0.38, 0.3), new(0.55, 0.25, 0.4, 0.4), new(0.85, 0.66, 0.1, 0.04)];

    [Fact]
    public void Columns_AreFramedOnce_InTheOrderTheyAreRead() =>
        Assert.Equal([new(0.1, 0.25, 0.4, 0.5), new(0.55, 0.25, 0.4, 0.4)], TextFrames.Around(Page, [2, 3, 4]));

    [Fact]
    public void ParagraphsWithSomethingElseBetweenThem_KeepTheirOwnFrame() =>
        Assert.Equal([Page[0], Page[2]], TextFrames.Around([Page[0], new(0.1, 0.12, 0.8, 0.1), Page[2]], [0, 2]));

    [Fact]
    public async Task Finder_FramesTheBlocksChosenByTheModel()
    {
        // Both services give the same made-up answer: each one only reads its own part.
        using var azure = new FakeAzure("""
            {"pages":[{"markdown":"Titre\n\nLe chat dort.\n\nIl rêve.","dimensions":{"width":1000,"height":1000},"blocks":[
              {"content":"Titre","top_left_x":100,"top_left_y":0,"bottom_right_x":900,"bottom_right_y":50},
              {"content":"Le chat dort.","top_left_x":100,"top_left_y":100,"bottom_right_x":900,"bottom_right_y":200},
              {"content":"Il rêve.","top_left_x":100,"top_left_y":210,"bottom_right_x":900,"bottom_right_y":300}]}],
             "output":[{"content":[{"text":"{\"blocks\":[1,2,2,9]}"}]}]}
            """);
        Assert.Equal([new(0.1, 0.1, 0.8, 0.2)], await FindAsync(azure));
        Assert.Contains("Bloc 1 (de 100, 100", azure.Body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Finder_OnAPageWithoutBlocks_FindsNothing_AndDoesNotAskTheModel()
    {
        using var azure = new FakeAzure("""{"pages":[{"markdown":"Le chat dort."}]}""");
        Assert.Empty(await FindAsync(azure));
        Assert.Single(azure.Requests);
    }

    [Fact]
    public async Task Reader_KeepsThePunctuation_AndLosesTheMarkdown()
    {
        using var azure = new FakeAzure("""{"pages":[{"markdown":"# Dictée\n\n![img-0.jpeg](img-0.jpeg)\n\n**Un** problème ? « Non ! »\n\n- Il part - enfin.\n\n---"}]}""");
        using var http = azure.Client();
        Assert.Equal("Dictée\nUn problème ? « Non ! »\nIl part - enfin.", await new MistralTextReader(new(http, Settings, Meter())).ReadAsync(Photo, CancellationToken.None));
    }

    [Fact]
    public async Task Text_IsFramedWithAMargin_ChargedAndNotKept()
    {
        using var app = new SchoolApp();
        app.TextFinder.Places = [new(0.1, 0.25, 0.4, 0.5), new(0.55, 0.25, 0.4, 0.4)];
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var before = await CreditsAsync(anne);
        Assert.Equal([new(SourceFrameKind.Text, new(0.094, 0.244, 0.412, 0.512)), new(SourceFrameKind.Text, new(0.544, 0.244, 0.412, 0.412))], await FramesAsync(anne, TextPath));
        Assert.True(await CreditsAsync(anne) < before);
        Assert.Empty(Directory.GetFiles(app.StoragePath));
    }

    [Fact]
    public async Task Exercises_AreFramedWithTheirAnswers_WithoutWhatIsAround()
    {
        using var app = new SchoolApp();
        app.ZoneFinder.Zones = new(null,
        [
            new(ZoneKind.Around, null, new(0, 0, 1, 0.1)),
            new(ZoneKind.OtherSheet, null, new(0.9, 0.1, 0.1, 0.1)),
            new(ZoneKind.Answers, "2", new(0.2, 0.5, 0.3, 0.2)),
            new(ZoneKind.BlankSheet, null, new(0.2, 0.2, 0.5, 0.2)),
            new(ZoneKind.FilledSheet, null, new(0.2, 0.8, 0.5, 0.1))
        ]);
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var frames = await FramesAsync(anne, ExercisesPath, DrawnPhoto.Jpeg());
        Assert.Equal([SourceFrameKind.Questions, SourceFrameKind.Answers, SourceFrameKind.AnsweredQuestions], frames.Select(f => f.Kind));

        // The end of a line of answers is often cut: it goes on to the edge of the photo.
        Assert.Equal(new(0.17, 0.488, 0.83, 0.224), frames[1].Place);
        Assert.Empty(Directory.GetFiles(app.StoragePath));
    }

    [Theory]
    [InlineData(TextPath)]
    [InlineData(ExercisesPath)]
    public async Task Photo_ThatCannotBeUsed_IsExplained(string path)
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        Assert.Equal(HttpStatusCode.BadRequest, (await anne.SendPhotoAsync(path, "bonjour"u8.ToArray())).StatusCode);
        Assert.Empty(await FramesAsync(anne, path, DrawnPhoto.Jpeg()));
        app.TextFinder.Failure = app.ZoneFinder.Failure = new HttpRequestException("over the quota");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await anne.SendPhotoAsync(path, DrawnPhoto.Jpeg())).StatusCode);
    }

    [Theory]
    [InlineData(TextPath)]
    [InlineData(ExercisesPath)]
    public async Task Frames_AreOnlyForATeacher_WhenReadingIsSetUp(string path)
    {
        using var app = new SchoolApp { ReadingKey = "" };
        using var visitor = await app.ClientAsync();
        Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.SendPhotoAsync(path)).StatusCode);
        using var anne = await app.TeacherAsync("anne@ecole.test");
        Assert.Equal(HttpStatusCode.Conflict, (await anne.SendPhotoAsync(path)).StatusCode);
    }

    private static readonly IOptions<FoundryOptions> Settings = Options.Create(new FoundryOptions { Endpoint = "https://reading.test", ApiKey = "made-up" });

    private static readonly PagePhoto Photo = new(() => new MemoryStream(SchoolRequests.Jpeg), "image/jpeg");

    private static AiMeter Meter() => new(Options.Create(new CreditOptions()));

    private static async Task<IReadOnlyList<WordPlace>> FindAsync(FakeAzure azure)
    {
        using var http = azure.Client();
        var meter = Meter();
        return await new BlockTextFinder(new(http, Settings, meter), new(http, Settings, meter)).FindAsync(Photo, CancellationToken.None);
    }

    private static async Task<decimal> CreditsAsync(HttpClient teacher) => (await teacher.JsonAsync("/api/credits")).GetProperty("remaining").GetDecimal();

    private static async Task<List<SourceFrame>> FramesAsync(HttpClient teacher, string path, byte[]? photo = null)
    {
        var frames = await (await teacher.SendPhotoAsync(path, photo)).EnsureSuccessStatusCode().Content.ReadFromJsonAsync<JsonElement>();
        return [.. frames.EnumerateArray().Select(f => new SourceFrame(Enum.Parse<SourceFrameKind>(f.GetProperty("kind").GetString()!), f.GetProperty("place").Deserialize<WordPlace>(JsonSerializerOptions.Web)!))];
    }
}
