using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;
using SkiaSharp;
using TeacherCorrector.Api.Credits;
using TeacherCorrector.Api.Foundry;
using TeacherCorrector.Api.Reading;

namespace TeacherCorrector.Api.Tests;

/// <summary>How a page of maths is cut into zones, and what each reader then sees of it.</summary>
public sealed class MathsZonesTests
{
    private static readonly WordPlace TopLeft = new(0, 0, 0.5, 0.5);
    private static readonly WordPlace TopRight = new(0.5, 0, 0.5, 0.5);
    private static readonly WordPlace Bottom = new(0, 0.5, 1, 0.5);

    [Fact]
    public async Task ZoneFinder_Answer_GivesTheZones()
    {
        var found = await FindAsync("""
            {"firstName":"Zoé","lastName":null,"zones":[
              {"kind":"Worksheet","exercise":null,"handwrittenAnswers":0,"left":100,"top":100,"right":900,"bottom":400},
              {"kind":"Worksheet","exercise":null,"handwrittenAnswers":3,"left":100,"top":100,"right":900,"bottom":400},
              {"kind":"Answers","exercise":"Exercice 2","handwrittenAnswers":0,"left":100,"top":500,"right":900,"bottom":1200},
              {"kind":"Drawing","exercise":null,"handwrittenAnswers":0,"left":0,"top":500,"right":90,"bottom":900},
              {"kind":"Answers","exercise":"3","handwrittenAnswers":0,"left":500,"top":500,"right":400,"bottom":500}]}
            """);
        Assert.Equal(new("Zoé", ""), found.Name);
        Assert.Equal(
            [
                new(ZoneKind.BlankSheet, null, new(0.1, 0.1, 0.8, 0.3)),
                new(ZoneKind.FilledSheet, null, new(0.1, 0.1, 0.8, 0.3)),
                new(ZoneKind.Answers, "2", new(0.1, 0.5, 0.8, 0.5)),
                new(ZoneKind.Around, null, new(0, 0.5, 0.09, 0.4)),
            ],
            found.Zones);
    }

    [Theory]
    [InlineData("a", "2", "2a")]
    [InlineData("a", null, "a")]
    [InlineData("3a", "2", "3a")]
    [InlineData("4", "2", "4")]
    [InlineData("", "2", "")]
    public void LetterOfAQuestion_TakesTheNumberOfItsExercise(string label, string? exercise, string expected) =>
        Assert.Equal(expected, MathsLabel.Complete(label, exercise));

    [Theory]
    [InlineData(1, "red", "green", "blue")]
    [InlineData(6, "blue", "red", "black")]
    [InlineData(3, "black", "blue", "green")]
    [InlineData(8, "green", "black", "red")]
    public async Task Photo_IsDrawnUpright(byte orientation, string topLeft, string topRight, string bottomLeft)
    {
        using var pixels = await OpenAsync(DrawnPhoto.Jpeg(orientation));
        var drawn = pixels!.Draw(WordPlace.WholePhoto, [], [], DrawnPhoto.Height);
        Assert.Equal((topLeft, topRight, bottomLeft), (DrawnPhoto.ColorAt(drawn, 0.25, 0.25), DrawnPhoto.ColorAt(drawn, 0.75, 0.25), DrawnPhoto.ColorAt(drawn, 0.25, 0.75)));
    }

    [Fact]
    public async Task PartOfAPhoto_IsEnlarged_WithoutWhatIsHidden()
    {
        using var pixels = await OpenAsync(DrawnPhoto.Jpeg());
        var drawn = pixels!.Draw(new(0, 0.25, 1, 0.5), [TopRight, Bottom], [new(0, 0.5, 0.5, 0.5)], 1000);
        using var content = drawn.Open();
        using var bitmap = SKBitmap.Decode(content);
        Assert.Equal((1000, 1000), (bitmap.Width, bitmap.Height));
        Assert.Equal(["red", "paper", "blue", "paper"],
            new[] { (0.25, 0.25), (0.75, 0.25), (0.25, 0.75), (0.75, 0.75) }.Select(p => DrawnPhoto.ColorAt(drawn, p.Item1, p.Item2)));
    }

    [Fact]
    public async Task DamagedPhoto_IsNotDrawn()
    {
        Assert.Null(await OpenAsync(SchoolRequests.Jpeg));
        Assert.Null(await OpenAsync(DrawnPhoto.Jpeg()[..400]));
    }

    [Fact]
    public async Task BlankWorksheet_IsHiddenFromTheSecondReader_AndSetAside()
    {
        using var app = new SchoolApp();
        app.ZoneFinder.Zones = new(null, [new(ZoneKind.Answers, "2", Bottom), new(ZoneKind.BlankSheet, null, TopLeft)]);
        app.MathsReader.Parts.Enqueue(new(null, [new("2a", "3/2 = 4", true)]));
        app.MathsReader.Parts.Enqueue(new(null, [new("a", "3 x 1/2 = 5", true)]));
        app.MathsSecondReader.Lines = ["3 x 1/2 = 5"];
        using var anne = await app.TeacherAsync("anne@ecole.test");

        // The worksheet is above the answers: it is read first, but shown after them.
        Assert.Equal("2a) 3 x 1/2 = 5|~3/2 ~= ~4", await ReadCopyAsync(app, anne, DrawnPhoto.Jpeg()));
        var seen = new PagePhoto(() => new MemoryStream(app.MathsSecondReader.Photo), "image/jpeg");
        Assert.Equal(("paper", "green", "blue"), (DrawnPhoto.ColorAt(seen, 0.25, 0.25), DrawnPhoto.ColorAt(seen, 0.75, 0.25), DrawnPhoto.ColorAt(seen, 0.25, 0.75)));
    }

    [Fact]
    public async Task AnswersOutsideOfEveryZone_AreFoundByTheSecondReader()
    {
        using var app = new SchoolApp();
        app.ZoneFinder.Zones = new(null, [new(ZoneKind.Answers, "2", TopLeft)]);
        app.MathsReader.Page = new(null, [new("a", "3 + 4 = 7", true)]);
        app.MathsSecondReader.Lines = ["3 + 4 = 7", "5 + 4 = 9"];
        using var anne = await app.TeacherAsync("anne@ecole.test");
        Assert.Equal("2a) 3 + 4 = 7|5? +? 4? =? 9?", await ReadCopyAsync(app, anne, DrawnPhoto.Jpeg()));
    }

    [Fact]
    public async Task PupilNameFoundWithTheZones_FilesTheCopy()
    {
        using var app = new SchoolApp();
        app.ZoneFinder.Zones = new(new("Zoé", ""), [new(ZoneKind.Answers, null, Bottom)]);
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var (classroom, _, students) = await anne.ClassAsync();
        var assignment = await CreateAsync(anne, classroom);
        (await anne.SendPhotoAsync($"/api/assignments/{assignment}/pages", DrawnPhoto.Jpeg())).EnsureSuccessStatusCode();
        await app.ReadNextAsync();
        var copies = (await anne.JsonAsync($"/api/assignments/{assignment}")).GetProperty("copies").EnumerateArray();
        Assert.Equal(students[0], copies.Single(c => c.GetProperty("pageIds").GetArrayLength() > 0).GetProperty("studentId").GetInt32());
    }

    public static TheoryData<string> ReadWhole => ["no answer", "only a blank worksheet", "too many zones", "damaged photo"];

    [Theory]
    [MemberData(nameof(ReadWhole))]
    public async Task PageWithoutUsableZones_IsReadWhole(string situation)
    {
        using var app = new SchoolApp();
        app.MathsReader.Page = new(null, [new("a", "3 + 4 = 7", true)]);
        app.MathsSecondReader.Lines = ["3 + 4 = 7"];
        app.ZoneFinder.Zones = new(null, situation switch
        {
            "only a blank worksheet" => [new(ZoneKind.BlankSheet, null, TopLeft)],
            "too many zones" => [.. Enumerable.Range(0, 9).Select(i => new PageZone(ZoneKind.Answers, null, new(0, i * 0.1, 1, 0.1)))],
            _ => [new(ZoneKind.Answers, null, Bottom)]
        });
        if (situation == "no answer") app.ZoneFinder.Failure = new HttpRequestException("over the quota");
        var photo = situation == "damaged photo" ? SchoolRequests.Jpeg : DrawnPhoto.Jpeg();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        Assert.Equal("a) 3 + 4 = 7", await ReadCopyAsync(app, anne, photo));
        Assert.Equal(1, app.MathsReader.Calls);
        Assert.Equal(photo, app.MathsSecondReader.Photo);
    }

    private static async Task<PageZones> FindAsync(string answer)
    {
        using var azure = new FakeAzure(JsonSerializer.Serialize(new { output = new[] { new { content = new[] { new { text = answer } } } } }));
        using var http = azure.Client();
        var options = Options.Create(new FoundryOptions { Endpoint = "https://reading.test", ApiKey = "test-key" });
        var photo = new PagePhoto(() => new MemoryStream(SchoolRequests.Jpeg), "image/jpeg");
        return await new ChatZoneFinder(new(http, options, new(Options.Create(new CreditOptions())))).FindAsync(photo, CancellationToken.None);
    }

    private static Task<PhotoPixels?> OpenAsync(byte[] photo) => PhotoPixels.OpenAsync(new(() => new MemoryStream(photo), "image/jpeg"), CancellationToken.None);

    private static Task<int> CreateAsync(HttpClient teacher, int classroom) => teacher.CreateAsync("/api/assignments",
        new { title = "Fractions", kind = "Maths", givenOn = "2026-12-01", referenceText = "2a) 3 + 4 = 7", maxScore = 20, classroomId = classroom });

    /// <summary>The lines read on a new copy, with "~" before a part set aside and "?" after a doubtful one.</summary>
    private static async Task<string> ReadCopyAsync(SchoolApp app, HttpClient teacher, byte[] photo)
    {
        var (classroom, _, students) = await teacher.ClassAsync();
        var assignment = await CreateAsync(teacher, classroom);
        (await teacher.SendPageAsync(assignment, students[0], photo)).EnsureSuccessStatusCode();
        Assert.True(await app.ReadNextAsync());
        var page = (await teacher.JsonAsync($"/api/assignments/{assignment}")).GetProperty("copies")[0].GetProperty("pageIds")[0].GetInt32();
        var lines = (await teacher.GetFromJsonAsync<JsonElement>($"/api/pages/{page}/reading")).GetProperty("lines").Deserialize<List<List<ReadWord>>>(JsonSerializerOptions.Web)!;
        return string.Join('|', lines.Select(line => string.Join(' ', line.Select(w => w.IsSetAside ? $"~{w.Text}" : w.IsDoubtful ? $"{w.Text}?" : w.Text))));
    }
}
