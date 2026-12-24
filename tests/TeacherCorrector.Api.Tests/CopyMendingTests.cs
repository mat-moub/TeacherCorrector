using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace TeacherCorrector.Api.Tests;

/// <summary>A teacher who sent the wrong photo, or corrected too much, can go back without losing the dictation.</summary>
public sealed class CopyMendingTests : IDisposable
{
    private static readonly byte[] OtherJpeg = [.. SchoolRequests.Jpeg, 4, 5, 6];
    private readonly SchoolApp app = new();

    public void Dispose() => app.Dispose();

    [Fact]
    public async Task Page_Replaced_KeepsItsPlace_AndIsReadAgain()
    {
        using var anne = await app.TeacherAsync("anne@ecole.test");
        app.MainReader.Lines = app.SecondReader.Lines = ["Le journal."];
        var (assignment, pages) = await SendAsync(anne, 2);
        await app.ReadNextAsync();

        app.MainReader.Lines = app.SecondReader.Lines = ["Le chat."];
        var replaced = await ReplaceAsync(anne, pages[0]);
        replaced.EnsureSuccessStatusCode();
        var page = (await replaced.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();

        Assert.Equal([page, pages[1]], await PagesAsync(anne, assignment));
        Assert.Equal(OtherJpeg, await anne.GetByteArrayAsync($"/api/pages/{page}/image"));
        Assert.Equal(HttpStatusCode.NotFound, (await anne.GetAsync($"/api/pages/{pages[0]}/image")).StatusCode);
        Assert.Equal(2, Directory.GetFiles(app.StoragePath).Length);
        Assert.Equal("Pending", (await ReadingAsync(anne, page)).GetProperty("status").GetString());
        while (await app.ReadNextAsync())
        {
        }

        Assert.Equal("Le chat.", Text((await ReadingAsync(anne, page)).GetProperty("lines")));
    }

    [Fact]
    public async Task Page_ReplacedWhileBeingRead_DoesNotTakeTheFormerText()
    {
        using var anne = await app.TeacherAsync("anne@ecole.test");
        app.MainReader.Lines = app.SecondReader.Lines = ["Le journal."];
        var (assignment, pages) = await SendAsync(anne, 1);
        app.MainReader.Meanwhile = async () => (await ReplaceAsync(anne, pages[0])).EnsureSuccessStatusCode();

        Assert.True(await app.ReadNextAsync());

        var page = Assert.Single(await PagesAsync(anne, assignment));
        Assert.Equal("Pending", (await ReadingAsync(anne, page)).GetProperty("status").GetString());
    }

    [Fact]
    public async Task Page_ReplacedByWhatIsNotAPhoto_StaysAsItWas()
    {
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var (assignment, pages) = await SendAsync(anne, 1);

        Assert.Equal(HttpStatusCode.BadRequest, (await ReplaceAsync(anne, pages[0], "<html>bonjour</html>"u8.ToArray())).StatusCode);

        Assert.Equal(pages, await PagesAsync(anne, assignment));
        Assert.Equal(SchoolRequests.Jpeg, await anne.GetByteArrayAsync($"/api/pages/{pages[0]}/image"));
        Assert.Single(Directory.GetFiles(app.StoragePath));
    }

    [Fact]
    public async Task Copy_Deleted_LeavesItsPupil_WhoCanBeGivenAnother()
    {
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var (assignment, _) = await SendAsync(anne, 2);
        var copy = (await anne.JsonAsync($"/api/assignments/{assignment}")).GetProperty("copies")[0];

        Assert.Equal(HttpStatusCode.NoContent, (await anne.DeleteAsync($"/api/copies/{copy.GetProperty("copyId").GetInt32()}")).StatusCode);

        Assert.Empty(await PagesAsync(anne, assignment));
        Assert.Empty(Directory.GetFiles(app.StoragePath));
        (await anne.SendPageAsync(assignment, copy.GetProperty("studentId").GetInt32(), SchoolRequests.Jpeg)).EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task Reading_OnceCorrected_StillTellsWhatWasRead()
    {
        using var anne = await app.TeacherAsync("anne@ecole.test");
        app.MainReader.Lines = app.SecondReader.Lines = ["Le cha dort."];
        var (_, pages) = await SendAsync(anne, 1);
        await app.ReadNextAsync();

        await CheckAsync(anne, pages[0], "Le chat");

        var reading = await ReadingAsync(anne, pages[0]);
        Assert.Equal("Le chat", Text(reading.GetProperty("lines")));
        Assert.Equal("Le cha dort.", Text(reading.GetProperty("original")));
    }

    [Fact]
    public async Task Grading_Restarted_ForgetsTheChanges()
    {
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var (address, _, _) = await GradedCopyAsync(anne);
        (await anne.PutAsJsonAsync(address, new { length = 2, hasCareBonus = true, mistakes = Array.Empty<object>() })).EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.NoContent, (await anne.DeleteAsync(address)).StatusCode);

        var grading = await (await anne.PostAsync(address, null)).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(3, grading.GetProperty("length").GetInt32());
        Assert.False(grading.GetProperty("hasCareBonus").GetBoolean());
    }

    [Fact]
    public async Task ApprovedScore_HoldsItsCopy_UntilItIsReopened()
    {
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var (address, copy, page) = await GradedCopyAsync(anne);
        (await anne.PutAsync($"{address}/approval", null)).EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.Conflict, (await ReplaceAsync(anne, page)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await anne.DeleteAsync($"/api/copies/{copy}")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await anne.DeleteAsync(address)).StatusCode);
        Assert.Single(Directory.GetFiles(app.StoragePath));

        (await anne.DeleteAsync($"{address}/approval")).EnsureSuccessStatusCode();
        (await ReplaceAsync(anne, page)).EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task Changes_WithoutASession_OrToAnotherTeachersCopy_AreRefused()
    {
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var (address, copy, page) = await GradedCopyAsync(anne);
        using var nobody = await app.ClientAsync();
        using var paul = await app.TeacherAsync("paul@ecole.test");
        foreach (var (client, expected) in new[] { (nobody, HttpStatusCode.Unauthorized), (paul, HttpStatusCode.NotFound) })
        {
            Assert.Equal(expected, (await ReplaceAsync(client, page)).StatusCode);
            Assert.Equal(expected, (await client.DeleteAsync($"/api/copies/{copy}")).StatusCode);
            Assert.Equal(expected, (await client.DeleteAsync(address)).StatusCode);
        }

        Assert.Equal(SchoolRequests.Jpeg, await anne.GetByteArrayAsync($"/api/pages/{page}/image"));
    }

    [Fact]
    public async Task Example_KeepsItsPhotos()
    {
        using var anne = await app.TeacherAsync("anne@ecole.test");
        (await anne.PostAsync("/api/guides/example", null)).EnsureSuccessStatusCode();
        var assignment = (await anne.JsonAsync("/api/assignments"))[0].GetProperty("id").GetInt32();

        Assert.Equal(HttpStatusCode.Conflict, (await ReplaceAsync(anne, (await PagesAsync(anne, assignment))[0])).StatusCode);
    }

    [Fact]
    public async Task Trial_CanMendItsMistakes_WithoutLosingAPhoto()
    {
        using var visitor = await app.ClientAsync();
        (await visitor.PostAsync("/api/demo", null)).EnsureSuccessStatusCode();
        var assignment = (await visitor.JsonAsync("/api/demo")).GetProperty("assignmentId").GetInt32();
        var students = (await visitor.JsonAsync($"/api/assignments/{assignment}")).GetProperty("copies").EnumerateArray().Select(c => c.GetProperty("studentId").GetInt32()).ToArray();
        foreach (var student in students)
        {
            (await visitor.SendPageAsync(assignment, student, SchoolRequests.Jpeg)).EnsureSuccessStatusCode();
        }

        (await ReplaceAsync(visitor, (await PagesAsync(visitor, assignment))[0])).EnsureSuccessStatusCode();
        Assert.Equal(0, await PhotosLeftAsync(visitor));
        var pages = await PagesAsync(visitor, assignment);
        (await visitor.DeleteAsync($"/api/pages/{pages[0]}")).EnsureSuccessStatusCode();
        Assert.Equal(1, await PhotosLeftAsync(visitor));
        (await visitor.SendPageAsync(assignment, students[0], SchoolRequests.Jpeg)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Conflict, (await visitor.SendPageAsync(assignment, students[0], SchoolRequests.Jpeg)).StatusCode);
    }

    private static async Task<int> PhotosLeftAsync(HttpClient visitor) => (await visitor.JsonAsync("/api/demo")).GetProperty("photosLeft").GetInt32();

    /// <summary>Sends the copy of the first pupil of a new class.</summary>
    private static async Task<(int Assignment, int[] Pages)> SendAsync(HttpClient teacher, int pages)
    {
        var (_, assignment, students) = await teacher.ClassAsync();
        for (var i = 0; i < pages; i++)
        {
            (await teacher.SendPageAsync(assignment, students[0], SchoolRequests.Jpeg)).EnsureSuccessStatusCode();
        }

        return (assignment, await PagesAsync(teacher, assignment));
    }

    /// <summary>The pages of the first pupil of the class.</summary>
    private static async Task<int[]> PagesAsync(HttpClient teacher, int assignment) =>
        [.. (await teacher.JsonAsync($"/api/assignments/{assignment}")).GetProperty("copies")[0].GetProperty("pageIds").EnumerateArray().Select(p => p.GetInt32())];

    private static async Task<HttpResponseMessage> ReplaceAsync(HttpClient teacher, int page, byte[]? photo = null)
    {
        using var form = new MultipartFormDataContent();
        using var file = new ByteArrayContent(photo ?? OtherJpeg);
        file.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
        form.Add(file, "file", "photo.jpg");
        return await teacher.PutAsync($"/api/pages/{page}/image", form);
    }

    private static Task<JsonElement> ReadingAsync(HttpClient teacher, int page) => teacher.JsonAsync($"/api/pages/{page}/reading");

    private static string Text(JsonElement lines) =>
        string.Join(' ', lines.EnumerateArray().SelectMany(l => l.EnumerateArray()).Select(w => w.GetProperty("text").GetString()));

    private static async Task CheckAsync(HttpClient teacher, int page, string text) =>
        (await teacher.PutAsJsonAsync($"/api/pages/{page}/reading", new { isChecked = true, lines = new[] { text.Split(' ').Select(w => new { text = w }) } })).EnsureSuccessStatusCode();

    /// <summary>A copy checked, its grading proposed. The address is the one of the grading.</summary>
    private async Task<(string Address, int Copy, int Page)> GradedCopyAsync(HttpClient teacher)
    {
        app.MainReader.Lines = app.SecondReader.Lines = ["Le cha dort."];
        var (assignment, pages) = await SendAsync(teacher, 1);
        await app.ReadNextAsync();
        await CheckAsync(teacher, pages[0], "Le cha dort.");
        var copy = (await teacher.JsonAsync($"/api/assignments/{assignment}")).GetProperty("copies")[0];
        var address = $"/api/assignments/{assignment}/students/{copy.GetProperty("studentId").GetInt32()}/grading";
        (await teacher.PostAsync(address, null)).EnsureSuccessStatusCode();
        return (address, copy.GetProperty("copyId").GetInt32(), pages[0]);
    }
}
