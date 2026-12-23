using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace TeacherCorrector.Api.Tests;

public sealed class PageReadingTests
{
    [Fact]
    public async Task Page_OnceRead_ShowsTheWordsToCheck()
    {
        using var app = new SchoolApp();
        app.MainReader.Lines = ["Le cha dort", "dans le jardain"];
        app.SecondReader.Lines = ["Le chat dort", "dans le jardain"];
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var copy = await SendCopyAsync(anne);
        Assert.Equal("Pending", await StatusAsync(anne, copy));

        Assert.True(await app.ReadNextAsync());
        Assert.Equal([SchoolRequests.Jpeg, SchoolRequests.Jpeg], new[] { app.MainReader.Photo, app.SecondReader.Photo });

        Assert.Equal("Done", await StatusAsync(anne, copy));
        var reading = await anne.JsonAsync($"/api/pages/{copy.Page}/reading");
        var lines = reading.GetProperty("lines");
        Assert.Equal(2, lines.GetArrayLength());
        Assert.Equal("cha", lines[0][1].GetProperty("text").GetString());
        Assert.Equal("chat", lines[0][1].GetProperty("alternative").GetString());
        Assert.True(lines[0][1].GetProperty("isDoubtful").GetBoolean());
        Assert.False(lines[1][2].GetProperty("isDoubtful").GetBoolean());
        Assert.False(await app.ReadNextAsync());
    }

    [Fact]
    public async Task Reading_WithoutASession_IsRefused()
    {
        using var app = new SchoolApp();
        using var visitor = await app.ClientAsync();
        Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.GetAsync("/api/pages/1/reading")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await SaveAsync(visitor, 1, true, "Le")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.PostAsync("/api/assignments/1/students/1/reading", null)).StatusCode);
    }

    [Fact]
    public async Task Reading_OfAnotherTeachersCopy_IsNotFound()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var copy = await SendCopyAsync(anne);
        using var paul = await app.TeacherAsync("paul@ecole.test");
        Assert.Equal(HttpStatusCode.NotFound, (await paul.GetAsync($"/api/pages/{copy.Page}/reading")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SaveAsync(paul, copy.Page, true, "Le")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await RetryAsync(paul, copy)).StatusCode);
    }

    [Fact]
    public async Task Reading_ThatFails_IsTriedAgainLater()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var copy = await SendCopyAsync(anne);
        app.SecondReader.Failure = new HttpRequestException("over the quota");
        Assert.True(await app.ReadNextAsync());
        Assert.Equal("Pending", await StatusAsync(anne, copy));
        Assert.False(await app.ReadNextAsync());

        app.SecondReader.Failure = null;
        app.Clock.Advance(TimeSpan.FromMinutes(1));
        Assert.True(await app.ReadNextAsync());
        Assert.Equal("Done", await StatusAsync(anne, copy));
    }

    [Fact]
    public async Task Reading_ThatKeepsFailing_Stops_UntilTheTeacherAsksAgain()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var copy = await SendCopyAsync(anne);
        app.MainReader.Failure = new TaskCanceledException();
        var attempts = 0;
        while (await app.ReadNextAsync())
        {
            attempts++;
            app.Clock.Advance(TimeSpan.FromMinutes(30));
        }

        Assert.Equal(5, attempts);
        Assert.Equal("Failed", await StatusAsync(anne, copy));

        app.MainReader.Failure = null;
        Assert.Equal(HttpStatusCode.Accepted, (await RetryAsync(anne, copy)).StatusCode);
        Assert.True(await app.ReadNextAsync());
        Assert.Equal("Done", await StatusAsync(anne, copy));
    }

    [Fact]
    public async Task Page_BeingRead_IsNotTakenTwice()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        await SendCopyAsync(anne);
        app.MainReader.Meanwhile = async () => Assert.False(await app.ReadNextAsync());
        Assert.True(await app.ReadNextAsync());
        Assert.Equal(1, app.MainReader.Calls);
    }

    [Fact]
    public async Task Page_BeingReadWhenTheApplicationStops_IsTakenBack()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var copy = await SendCopyAsync(anne);
        using var stop = new CancellationTokenSource();
        app.MainReader.Meanwhile = async () =>
        {
            await stop.CancelAsync();
            stop.Token.ThrowIfCancellationRequested();
        };
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => app.ReadNextAsync(stop.Token));

        app.MainReader.Meanwhile = null;
        app.Clock.Advance(TimeSpan.FromMinutes(10));
        Assert.True(await app.ReadNextAsync());
        Assert.Equal("Done", await StatusAsync(anne, copy));
    }

    [Fact]
    public async Task Page_DeletedWhileBeingRead_LeavesNothing()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var copy = await SendCopyAsync(anne);
        app.MainReader.Meanwhile = async () => (await anne.DeleteAsync($"/api/pages/{copy.Page}")).EnsureSuccessStatusCode();
        Assert.True(await app.ReadNextAsync());
        Assert.Equal(HttpStatusCode.NotFound, (await anne.GetAsync($"/api/pages/{copy.Page}/reading")).StatusCode);
        Assert.False(await app.ReadNextAsync());
    }

    [Fact]
    public async Task Page_OnceRead_CanBeDeletedWithItsReading()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var copy = await SendCopyAsync(anne);
        await app.ReadNextAsync();
        Assert.Equal(HttpStatusCode.NoContent, (await anne.DeleteAsync($"/api/assignments/{copy.Assignment}")).StatusCode);
    }

    [Fact]
    public async Task Page_InWebp_FailsWithoutBeingSent()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var copy = await SendCopyAsync(anne, "RIFF1234WEBP"u8.ToArray());
        Assert.True(await app.ReadNextAsync());
        Assert.Equal("Failed", await StatusAsync(anne, copy));
        Assert.Equal(0, app.MainReader.Calls);
    }

    [Fact]
    public async Task Copy_WithoutReadingSetUp_IsOnlyReceived()
    {
        using var app = new SchoolApp { ReadingKey = "" };
        using var anne = await app.TeacherAsync("anne@ecole.test");
        Assert.Null(await StatusAsync(anne, await SendCopyAsync(anne)));
    }

    [Fact]
    public async Task Reading_CorrectedByTheTeacher_IsKept_AndChecksTheCopy()
    {
        using var app = new SchoolApp();
        app.MainReader.Lines = ["Le cha dort"];
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var copy = await SendCopyAsync(anne);
        await app.ReadNextAsync();

        Assert.Equal(HttpStatusCode.NoContent, (await SaveAsync(anne, copy.Page, false, "Le", "cha?")).StatusCode);
        Assert.Equal("Done", await StatusAsync(anne, copy));
        Assert.Equal(HttpStatusCode.NoContent, (await SaveAsync(anne, copy.Page, true, "Le", "chas")).StatusCode);
        Assert.Equal("Checked", await StatusAsync(anne, copy));

        var lines = (await anne.JsonAsync($"/api/pages/{copy.Page}/reading")).GetProperty("lines");
        Assert.Equal(["Le", "chas"], Assert.Single(lines.EnumerateArray()).EnumerateArray().Select(w => w.GetProperty("text").GetString()));
        Assert.False(await app.ReadNextAsync());
    }

    [Fact]
    public async Task Words_KeepTheirPlace_WhenTheTeacherSavesThem()
    {
        using var app = new SchoolApp();
        app.MainReader.Lines = app.SecondReader.Lines = ["Le"];
        app.MainReader.Place = new(0.1, 0.2, 0.3, 0.05);
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var copy = await SendCopyAsync(anne);
        await app.ReadNextAsync();
        var address = $"/api/pages/{copy.Page}/reading";

        var lines = (await anne.JsonAsync(address)).GetProperty("lines");
        (await anne.PutAsJsonAsync(address, new { lines, isChecked = true })).EnsureSuccessStatusCode();

        var place = (await anne.JsonAsync(address)).GetProperty("lines")[0][0].GetProperty("place");
        Assert.Equal([0.1, 0.2, 0.3, 0.05], new[] { "left", "top", "width", "height" }.Select(side => place.GetProperty(side).GetDouble()));
    }

    [Fact]
    public async Task Word_PlacedOutsideThePhoto_IsRefused()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var copy = await SendCopyAsync(anne);
        await app.ReadNextAsync();
        var word = new { text = "Le", isDoubtful = false, place = new { left = 2, top = 0, width = 0.1, height = 0.1 } };
        var response = await anne.PutAsJsonAsync($"/api/pages/{copy.Page}/reading", new { lines = new[] { new[] { word } }, isChecked = true });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("cha?")]
    [InlineData("")]
    [InlineData("deux mots")]
    public async Task Reading_WithADoubtOrAnInvalidWord_CannotBeChecked(string word)
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var copy = await SendCopyAsync(anne);
        await app.ReadNextAsync();
        Assert.Equal(HttpStatusCode.BadRequest, (await SaveAsync(anne, copy.Page, true, "Le", word)).StatusCode);
        Assert.Equal("Done", await StatusAsync(anne, copy));
    }

    [Fact]
    public async Task Page_NotReadYet_CannotBeChecked()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var copy = await SendCopyAsync(anne);
        Assert.Equal(HttpStatusCode.Conflict, (await SaveAsync(anne, copy.Page, true, "Le")).StatusCode);
    }

    /// <summary>Saves a single line; a word that ends with a question mark is still doubtful.</summary>
    private static Task<HttpResponseMessage> SaveAsync(HttpClient teacher, int page, bool isChecked, params string[] words) =>
        teacher.PutAsJsonAsync($"/api/pages/{page}/reading", new { isChecked, lines = new[] { words.Select(w => new { text = w.TrimEnd('?'), isDoubtful = w.EndsWith('?') }) } });

    private static async Task<SentCopy> SendCopyAsync(HttpClient teacher, byte[]? photo = null)
    {
        var (_, assignment, students) = await teacher.ClassAsync();
        (await teacher.SendPageAsync(assignment, students[0], photo ?? SchoolRequests.Jpeg)).EnsureSuccessStatusCode();
        var copy = await CopyAsync(teacher, assignment);
        return new(assignment, students[0], copy.GetProperty("pageIds")[0].GetInt32());
    }

    private static async Task<JsonElement> CopyAsync(HttpClient teacher, int assignment) =>
        (await teacher.JsonAsync($"/api/assignments/{assignment}")).GetProperty("copies")[0];

    private static async Task<string?> StatusAsync(HttpClient teacher, SentCopy copy) => (await CopyAsync(teacher, copy.Assignment)).GetProperty("reading").GetString();

    private static Task<HttpResponseMessage> RetryAsync(HttpClient teacher, SentCopy copy) =>
        teacher.PostAsync($"/api/assignments/{copy.Assignment}/students/{copy.Student}/reading", null);

    private sealed record SentCopy(int Assignment, int Student, int Page);
}
