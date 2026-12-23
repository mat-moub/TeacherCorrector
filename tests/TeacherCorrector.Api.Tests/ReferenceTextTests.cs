using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace TeacherCorrector.Api.Tests;

public sealed class ReferenceTextTests
{
    private const string PhotoPath = "/api/reference-text/photo";

    [Fact]
    public async Task Photo_GivesItsText_AndIsNotKept()
    {
        using var app = new SchoolApp();
        app.SecondReader.Lines = ["Le chat dort.", "Il rêve."];
        using var anne = await app.TeacherAsync("anne@ecole.test");
        Assert.Equal("Le chat dort.\nIl rêve.", await TextAsync(await anne.SendPhotoAsync(PhotoPath)));
        Assert.Equal(SchoolRequests.Jpeg, app.SecondReader.Photo);

        // The folder itself is only created with the first copy.
        Assert.Empty(Directory.GetFiles(app.StoragePath));
    }

    [Fact]
    public async Task Photo_ThatCannotBeRead_IsExplained()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        Assert.Equal(HttpStatusCode.BadRequest, (await anne.SendPhotoAsync(PhotoPath, "bonjour"u8.ToArray())).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await anne.SendPhotoAsync(PhotoPath)).StatusCode);
        app.SecondReader.Failure = new HttpRequestException("over the quota");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await anne.SendPhotoAsync(PhotoPath)).StatusCode);
    }

    [Fact]
    public async Task Text_IsDeducedFromTheCopies_WithoutTheNames_AndNotSaved()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var (_, assignment, students) = await anne.ClassAsync();
        Assert.Equal(HttpStatusCode.Conflict, (await DeduceAsync(anne, assignment)).StatusCode);

        app.Sorter.Outside = ["Zoé"];
        app.MainReader.Lines = app.SecondReader.Lines = ["Zoé", "Le cha dort"];
        (await anne.SendPageAsync(assignment, students[0], SchoolRequests.Jpeg)).EnsureSuccessStatusCode();
        await app.ReadNextAsync();
        Assert.Equal("Le chat dort.", await TextAsync(await DeduceAsync(anne, assignment)));
        Assert.Equal(["Le cha dort"], app.Deducer.Copies);

        app.Deducer.Failure = new TaskCanceledException();
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await DeduceAsync(anne, assignment)).StatusCode);
    }

    [Fact]
    public async Task Text_IsOnlyForTheTeacherOfTheClass()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var (_, assignment, _) = await anne.ClassAsync();
        using var paul = await app.TeacherAsync("paul@ecole.test");
        Assert.Equal(HttpStatusCode.NotFound, (await DeduceAsync(paul, assignment)).StatusCode);
        using var visitor = await app.ClientAsync();
        Assert.Equal(HttpStatusCode.Unauthorized, (await DeduceAsync(visitor, assignment)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.SendPhotoAsync(PhotoPath)).StatusCode);
    }

    [Fact]
    public async Task WithoutReadingSetUp_NothingIsProposed()
    {
        using var app = new SchoolApp { ReadingKey = "" };
        using var anne = await app.TeacherAsync("anne@ecole.test");
        Assert.Equal(HttpStatusCode.Conflict, (await anne.SendPhotoAsync(PhotoPath)).StatusCode);
    }

    private static Task<HttpResponseMessage> DeduceAsync(HttpClient teacher, int assignment) => teacher.PostAsync($"/api/assignments/{assignment}/reference-text", null);

    private static async Task<string?> TextAsync(HttpResponseMessage response) =>
        (await response.EnsureSuccessStatusCode().Content.ReadFromJsonAsync<JsonElement>()).GetProperty("text").GetString();
}
