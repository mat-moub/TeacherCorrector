using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using TeacherCorrector.Api.Credits;
using TeacherCorrector.Api.Foundry;
using TeacherCorrector.Api.Reading;

namespace TeacherCorrector.Api.Tests;

/// <summary>The copies of a maths assignment, from their photo to the numbers to check.</summary>
public sealed class MathsReadingTests
{
    private static readonly PagePhoto Photo = new(() => new MemoryStream(SchoolRequests.Jpeg), "image/jpeg");

    [Fact]
    public async Task Maths_AreReadByTheirOwnReaders()
    {
        using var app = new SchoolApp();
        app.MathsReader.Page = new(null, [new("", "Mardi 12 janvier", false), new("1a", "3 + 1/4 = 13/4", true)]);
        app.MathsSecondReader.Lines = ["3 + 1/4 = 73/4"];
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var copy = await SendCopyAsync(anne, "Maths");

        Assert.True(await app.ReadNextAsync());

        Assert.Equal("~Mardi ~12 ~janvier|1a) 3 + 1/4 = 13/4?73/4", await TextAsync(anne, copy.Page));
        Assert.Equal((0, 0, 1), (app.MainReader.Calls, app.SecondReader.Calls, app.MathsSecondReader.Calls));
    }

    [Fact]
    public async Task Maths_OnceEveryDoubtIsSettled_CanBeChecked()
    {
        using var app = new SchoolApp();
        app.MathsReader.Page = new(null, [new("1a", "3 + 1/4 = 13/4", true)]);
        app.MathsSecondReader.Lines = ["3 + 1/4 = 13/4"];
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var copy = await SendCopyAsync(anne, "Maths");
        await app.ReadNextAsync();
        var address = $"/api/pages/{copy.Page}/reading";
        var lines = (await anne.JsonAsync(address)).GetProperty("lines");
        Assert.Equal(HttpStatusCode.NoContent, (await anne.PutAsJsonAsync(address, new { lines, isChecked = true })).StatusCode);
        Assert.Equal("Checked", (await anne.JsonAsync(address)).GetProperty("status").GetString());
    }

    [Fact]
    public async Task MathsCopy_WithoutItsPupil_IsFiledByTheNameReadOnIt()
    {
        using var app = new SchoolApp();
        app.MathsReader.Page = new(new("Zoé", ""), []);
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var (classroom, _, students) = await anne.ClassAsync();
        var assignment = await CreateAsync(anne, classroom, "Maths");
        (await anne.SendPhotoAsync($"/api/assignments/{assignment}/pages")).EnsureSuccessStatusCode();
        await app.ReadNextAsync();
        var copies = (await anne.JsonAsync($"/api/assignments/{assignment}")).GetProperty("copies").EnumerateArray();
        Assert.Equal(students[0], copies.Single(c => c.GetProperty("pageIds").GetArrayLength() > 0).GetProperty("studentId").GetInt32());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Maths_WhenAReaderFails_AreTriedAgainLater(bool isMain)
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var copy = await SendCopyAsync(anne, "Maths");
        var failure = new HttpRequestException("over the quota");
        if (isMain) app.MathsReader.Failure = failure;
        else app.MathsSecondReader.Failure = failure;
        await app.ReadNextAsync();
        Assert.Equal("Pending", await StatusAsync(anne, copy.Page));

        app.MathsReader.Failure = app.MathsSecondReader.Failure = null;
        app.Clock.Advance(TimeSpan.FromMinutes(1));
        await app.ReadNextAsync();
        Assert.Equal("Done", await StatusAsync(anne, copy.Page));
    }

    [Fact]
    public async Task AssignmentOfAnotherKind_IsReadAgain_ByTheRightReaders()
    {
        using var app = new SchoolApp();
        app.MainReader.Lines = app.SecondReader.Lines = ["3 1"];
        app.MathsReader.Page = new(null, [new("", "3 + 1 = 4", true)]);
        app.MathsSecondReader.Lines = ["3 + 1 = 4"];
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var copy = await SendCopyAsync(anne, "Dictation");
        await app.ReadNextAsync();
        Assert.Equal("3 1", await TextAsync(anne, copy.Page));

        (await SaveAsync(anne, copy, "Maths")).EnsureSuccessStatusCode();
        Assert.Equal("Pending", await StatusAsync(anne, copy.Page));
        Assert.True(await app.ReadNextAsync());
        Assert.Equal("3 + 1 = 4", await TextAsync(anne, copy.Page));
    }

    [Fact]
    public async Task AssignmentOfAnotherKind_WhileACopyIsRead_StartsItOver()
    {
        using var app = new SchoolApp();
        app.MainReader.Lines = app.SecondReader.Lines = ["3 1"];
        app.MathsReader.Page = new(null, [new("", "3 = 3", true)]);
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var copy = await SendCopyAsync(anne, "Dictation");
        app.MainReader.Meanwhile = async () => (await SaveAsync(anne, copy, "Maths")).EnsureSuccessStatusCode();
        await app.ReadNextAsync();
        Assert.Equal("Pending", await StatusAsync(anne, copy.Page));
        await app.ReadNextAsync();
        Assert.Equal("3? =? 3?", await TextAsync(anne, copy.Page));
    }

    [Fact]
    public async Task Assignment_OfTheSameKind_KeepsWhatWasRead()
    {
        using var app = new SchoolApp();
        app.MathsReader.Page = new(null, [new("", "3 = 3", true)]);
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var copy = await SendCopyAsync(anne, "Maths");
        await app.ReadNextAsync();
        (await SaveAsync(anne, copy, "Maths")).EnsureSuccessStatusCode();
        Assert.Equal("Done", await StatusAsync(anne, copy.Page));
    }

    [Fact]
    public async Task ApprovedDictation_CannotBecomeMaths()
    {
        using var app = new SchoolApp();
        app.MainReader.Lines = app.SecondReader.Lines = ["Le chat dort."];
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var copy = await SendCopyAsync(anne, "Dictation");
        await app.ReadNextAsync();
        var address = $"/api/pages/{copy.Page}/reading";
        var lines = (await anne.JsonAsync(address)).GetProperty("lines");
        (await anne.PutAsJsonAsync(address, new { lines, isChecked = true })).EnsureSuccessStatusCode();
        var grading = $"/api/assignments/{copy.Assignment}/students/{copy.Student}/grading";
        (await anne.PostAsync(grading, null)).EnsureSuccessStatusCode();
        (await anne.PutAsync($"{grading}/approval", null)).EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.Conflict, (await SaveAsync(anne, copy, "Maths")).StatusCode);
        Assert.Equal("Le chat dort.", await TextAsync(anne, copy.Page));
    }

    [Fact]
    public async Task ChatModel_Answer_GivesTheQuestions()
    {
        var page = await ReadAsync("""
            {"firstName":"Zoé","lastName":null,"lines":[
              {"kind":"Example","label":"","text":"ex : 8/4 = 2"},
              {"kind":"Question","label":"1 a.","text":"3 + 4\n= 7"}]}
            """);
        Assert.Equal(new("Zoé", ""), page.Name);
        Assert.Equal([new("", "ex : 8/4 = 2", false), new("1a", "3 + 4", true), new("1a", "= 7", true)], page.Lines);
    }

    /// <summary>A question written in a frame was once taken for an instruction.</summary>
    [Fact]
    public async Task ChatModel_CalculationPutAround_IsStillAQuestion()
    {
        var page = await ReadAsync("""
            {"firstName":null,"lastName":null,"lines":[
              {"kind":"Around","label":"","text":"C 3 + 1/5"},
              {"kind":"Around","label":"","text":"Mardi 12 janvier 2027"}]}
            """);
        Assert.Equal([true, false], page.Lines.Select(l => l.IsQuestion));
    }

    [Fact]
    public async Task MathsOcrReader_KeepsSignsAndFractions()
    {
        var lines = await ReadOcrAsync("""{"pages":[{"markdown":"# Maths\n\na. $$\\frac{12}{4} = 3$$ ✓\n\n---"}]}""", new FakeReader());
        Assert.Equal(["Maths", "a 12/4 = 3"], lines.Take(2).Select(l => string.Join(' ', l.Select(w => w.Text))));
    }

    [Fact]
    public async Task MathsOcrReader_PlacesEachNumber_OnTheLineOfItsBlock()
    {
        var lines = await ReadOcrAsync(OneLine, new FakeReader());
        var line = Assert.Single(lines);
        Assert.Equal(["3", "+", "4", "=", "7"], line.Select(w => w.Text));
        Assert.Equal([0.1, 0.2, 0.3, 0.4, 0.5], line.Select(w => w.Place!.Left));
        Assert.All(line, w => Assert.Equal((0.1, 0.2, 0.05), (w.Place!.Width, w.Place.Top, w.Place.Height)));
    }

    /// <summary>The places of Mistral are those of the photo as it is stored, not as the teacher sees it.</summary>
    [Fact]
    public async Task MathsOcrReader_PhotoStoredSideways_IsPlacedAsItIsShown()
    {
        const string Sideways = """
            {"pages":[{"markdown":"7","dimensions":{"width":2000,"height":1000},"blocks":[
              {"content":"7","top_left_x":400,"top_left_y":700,"bottom_right_x":500,"bottom_right_y":900}]}]}
            """;
        var photo = new PagePhoto(() => new MemoryStream(ReaderTests.Jpeg(6, (2000, 1000))), "image/jpeg");
        var lines = await ReadOcrAsync(Sideways, new FakeReader(), photo);
        Assert.Equal(new WordPlace(0.1, 0.2, 0.2, 0.05), Assert.Single(Assert.Single(lines)).Place);
    }

    [Fact]
    public async Task MathsOcrReader_WithoutTheWordsOfTheOtherReader_StillReads()
    {
        var lines = await ReadOcrAsync(OneLine, new FakeReader { Failure = new HttpRequestException("over the quota") });
        Assert.All(Assert.Single(lines), w => Assert.NotNull(w.Place));
    }

    private const string OneLine = """
        {"pages":[{"markdown":"3 + 4 = 7","dimensions":{"width":1000,"height":2000},"blocks":[
          {"content":"3 + 4 = 7","top_left_x":100,"top_left_y":400,"bottom_right_x":600,"bottom_right_y":500}]}]}
        """;

    private static async Task<IReadOnlyList<IReadOnlyList<SeenWord>>> ReadOcrAsync(string answer, IPageReader wordFinder, PagePhoto? photo = null)
    {
        using var azure = new FakeAzure(answer);
        using var http = azure.Client();
        var reader = new MathsOcrReader(new(http, FoundryOptions(), Meter()), wordFinder, NullLogger<MathsOcrReader>.Instance);
        return await reader.ReadAsync(photo ?? Photo, CancellationToken.None);
    }

    private static async Task<MathsPage> ReadAsync(string answer)
    {
        using var azure = new FakeAzure(JsonSerializer.Serialize(new { output = new[] { new { content = new[] { new { text = answer } } } } }));
        using var http = azure.Client();
        return await new ChatMathsReader(new(http, FoundryOptions(), Meter())).ReadAsync(Photo, CancellationToken.None);
    }

    private static IOptions<FoundryOptions> FoundryOptions() => Options.Create(new FoundryOptions { Endpoint = "https://reading.test", ApiKey = "test-key" });

    private static AiMeter Meter() => new(Options.Create(new CreditOptions()));

    private static object Assignment(int classroom, string kind) =>
        new { title = "Devoir 1", kind, givenOn = "2026-12-01", referenceText = "Le chat dort.", maxScore = 20, classroomId = classroom };

    private static Task<int> CreateAsync(HttpClient teacher, int classroom, string kind) => teacher.CreateAsync("/api/assignments", Assignment(classroom, kind));

    private static Task<HttpResponseMessage> SaveAsync(HttpClient teacher, SentCopy copy, string kind) =>
        teacher.PutAsJsonAsync($"/api/assignments/{copy.Assignment}", Assignment(copy.Classroom, kind));

    private static async Task<SentCopy> SendCopyAsync(HttpClient teacher, string kind)
    {
        var (classroom, _, students) = await teacher.ClassAsync();
        var assignment = await CreateAsync(teacher, classroom, kind);
        (await teacher.SendPageAsync(assignment, students[0], SchoolRequests.Jpeg)).EnsureSuccessStatusCode();
        var copy = (await teacher.JsonAsync($"/api/assignments/{assignment}")).GetProperty("copies")[0];
        return new(classroom, assignment, students[0], copy.GetProperty("pageIds")[0].GetInt32());
    }

    private static async Task<string?> StatusAsync(HttpClient teacher, int page) => (await teacher.JsonAsync($"/api/pages/{page}/reading")).GetProperty("status").GetString();

    /// <summary>The lines read, with "~" before a part set aside and "?" after a doubtful one, then what else was read there.</summary>
    private static async Task<string> TextAsync(HttpClient teacher, int page)
    {
        var lines = (await teacher.JsonAsync($"/api/pages/{page}/reading")).GetProperty("lines").Deserialize<List<List<ReadWord>>>(JsonSerializerOptions.Web)!;
        return string.Join('|', lines.Select(line => string.Join(' ', line.Select(w => $"{(w.IsSetAside ? "~" : "")}{w.Text}{(w.IsDoubtful && !w.IsSetAside ? "?" + w.Alternative : "")}"))));
    }

    private sealed record SentCopy(int Classroom, int Assignment, int Student, int Page);
}
