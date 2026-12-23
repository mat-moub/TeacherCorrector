using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace TeacherCorrector.Api.Tests;

/// <summary>A reading always comes to an end, by itself or because the teacher stops it. The class has Zoé Bernard and Adam Petit.</summary>
public sealed class StuckReadingTests : IDisposable
{
    private const int MaxAttempts = 5;
    private readonly SchoolApp app = new();

    public void Dispose() => app.Dispose();

    [Theory]
    [InlineData("Zoé")]
    [InlineData("Adem")]
    [InlineData("Ilyès")]
    [InlineData(null)]
    public async Task Copy_NamedByTheTeacherWhileBeingRead_IsReadToTheEnd_AndKeepsItsPupil(string? nameRead)
    {
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var (assignment, copy) = await SendAsync(anne);
        app.Sorter.Name = nameRead is null ? null : new(nameRead, "");
        app.MainReader.Meanwhile = async () => (await AssignAsync(anne, copy)).EnsureSuccessStatusCode();
        Assert.True(await app.ReadNextAsync());

        var detail = await anne.JsonAsync($"/api/assignments/{assignment}");
        Assert.Empty(detail.GetProperty("unassigned").EnumerateArray());
        Assert.Equal(3, detail.GetProperty("copies").GetArrayLength());
        var received = Received(detail);
        Assert.Equal("Nouvelle", received.GetProperty("firstName").GetString());
        Assert.Equal("Done", received.GetProperty("reading").GetString());
        Assert.False(await app.ReadNextAsync());
    }

    [Fact]
    public async Task Reading_ThatCannotBeSaved_StopsAfterAFewAttempts()
    {
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var (assignment, copy) = await SendAsync(anne);
        (await AssignAsync(anne, copy)).EnsureSuccessStatusCode();
        app.UnsavedReadings.IsOn = true;
        for (var attempt = 0; attempt < MaxAttempts; attempt++)
        {
            Assert.True(await app.ReadNextAsync());
            app.Clock.Advance(TimeSpan.FromMinutes(30));
        }

        Assert.False(await app.ReadNextAsync());
        Assert.Equal("Failed", Received(await anne.JsonAsync($"/api/assignments/{assignment}")).GetProperty("reading").GetString());
    }

    [Fact]
    public async Task Page_WhoseReadingAlwaysStopsTheApplication_IsGivenUp()
    {
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var (assignment, _) = await SendAsync(anne);
        for (var attempt = 0; attempt < MaxAttempts; attempt++)
        {
            using var stop = new CancellationTokenSource();
            app.MainReader.Meanwhile = async () =>
            {
                await stop.CancelAsync();
                stop.Token.ThrowIfCancellationRequested();
            };
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => app.ReadNextAsync(stop.Token));
            app.Clock.Advance(TimeSpan.FromMinutes(10));
        }

        Assert.False(await app.ReadNextAsync());
        Assert.Equal("Failed", Waiting(await anne.JsonAsync($"/api/assignments/{assignment}")).GetProperty("reading").GetString());
    }

    [Fact]
    public async Task Reading_CancelledBeforeItStarts_IsNotMade_UntilTheTeacherAsksAgain()
    {
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var (assignment, copy) = await SendAsync(anne);
        Assert.Equal(HttpStatusCode.NoContent, (await CancelAsync(anne, copy)).StatusCode);
        Assert.False(await app.ReadNextAsync());
        Assert.Equal("Failed", Waiting(await anne.JsonAsync($"/api/assignments/{assignment}")).GetProperty("reading").GetString());

        var student = (await (await AssignAsync(anne, copy)).Content.ReadFromJsonAsync<JsonElement>()).GetProperty("studentId").GetInt32();
        (await anne.PostAsync($"/api/assignments/{assignment}/students/{student}/reading", null)).EnsureSuccessStatusCode();
        Assert.True(await app.ReadNextAsync());
        Assert.Equal("Done", Received(await anne.JsonAsync($"/api/assignments/{assignment}")).GetProperty("reading").GetString());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Reading_CancelledWhileItRuns_StaysCancelled(bool fails)
    {
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var (assignment, copy) = await SendAsync(anne);
        app.Sorter.Name = new("Zoé", "");
        app.MainReader.Failure = fails ? new HttpRequestException("over the quota") : null;
        app.MainReader.Meanwhile = async () => (await CancelAsync(anne, copy)).EnsureSuccessStatusCode();
        Assert.True(await app.ReadNextAsync());

        // What was read meanwhile is thrown away, the name included.
        Assert.Equal("Failed", Waiting(await anne.JsonAsync($"/api/assignments/{assignment}")).GetProperty("reading").GetString());
        app.Clock.Advance(TimeSpan.FromHours(1));
        Assert.False(await app.ReadNextAsync());
    }

    [Fact]
    public async Task Cancelling_ACopyAlreadyRead_ChangesNothing()
    {
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var (assignment, copy) = await SendAsync(anne);
        await app.ReadNextAsync();
        Assert.Equal(HttpStatusCode.NoContent, (await CancelAsync(anne, copy)).StatusCode);
        Assert.Equal("Done", Waiting(await anne.JsonAsync($"/api/assignments/{assignment}")).GetProperty("reading").GetString());
    }

    [Fact]
    public async Task Cancelling_IsRefused_ToVisitorsAndOtherTeachers()
    {
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var (_, copy) = await SendAsync(anne);
        using var paul = await app.TeacherAsync("paul@ecole.test");
        using var visitor = await app.ClientAsync();
        Assert.Equal(HttpStatusCode.NotFound, (await CancelAsync(paul, copy)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await CancelAsync(visitor, copy)).StatusCode);
        Assert.True(await app.ReadNextAsync());
    }

    private static Task<HttpResponseMessage> CancelAsync(HttpClient teacher, int copy) => teacher.DeleteAsync($"/api/copies/{copy}/reading");

    /// <summary>Gives the copy to a pupil added for it.</summary>
    private static Task<HttpResponseMessage> AssignAsync(HttpClient teacher, int copy) =>
        teacher.PutAsJsonAsync($"/api/copies/{copy}/student", new { firstName = "Nouvelle", lastName = "Durand" });

    private static JsonElement Received(JsonElement detail) => Assert.Single(detail.GetProperty("copies").EnumerateArray(), c => c.GetProperty("pageIds").GetArrayLength() > 0);

    private static JsonElement Waiting(JsonElement detail) => Assert.Single(detail.GetProperty("unassigned").EnumerateArray());

    /// <summary>Sends a page without its pupil.</summary>
    private static async Task<(int Assignment, int Copy)> SendAsync(HttpClient teacher)
    {
        var (_, assignment, _) = await teacher.ClassAsync();
        var response = await teacher.SendPhotoAsync($"/api/assignments/{assignment}/pages");
        response.EnsureSuccessStatusCode();
        return (assignment, (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("copyId").GetInt32());
    }
}
