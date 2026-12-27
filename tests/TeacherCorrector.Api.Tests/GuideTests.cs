using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace TeacherCorrector.Api.Tests;

/// <summary>The guided discovery of the features, and the example to practice on.</summary>
public sealed class GuideTests
{
    [Fact]
    public async Task DictationGuide_FollowsWhatTheTeacherDoes()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        Assert.Equal(0, Steps(await DictationAsync(anne)));
        var (_, assignment, students) = await anne.ClassAsync();
        var guide = await DictationAsync(anne);
        Assert.Equal(1, Steps(guide));
        Assert.Equal(3, Followed(guide).GetProperty("textWords").GetInt32());

        app.MainReader.Lines = ["Le chat dort."];
        (await anne.SendPageAsync(assignment, students[1], SchoolRequests.Jpeg)).EnsureSuccessStatusCode();
        guide = await DictationAsync(anne);
        Assert.Equal(2, Steps(guide));
        Assert.True(Followed(guide).GetProperty("isReading").GetBoolean());
        Assert.Equal(JsonValueKind.Null, Followed(guide).GetProperty("studentId").ValueKind);
        await app.ReadNextAsync();
        guide = await DictationAsync(anne);
        Assert.False(Followed(guide).GetProperty("isReading").GetBoolean());
        Assert.Equal(students[1], Followed(guide).GetProperty("studentId").GetInt32());

        await CheckAsync(anne, assignment, students[1]);
        guide = await DictationAsync(anne);
        Assert.Equal(3, Steps(guide));
        Assert.Equal(students[1], Followed(guide).GetProperty("studentId").GetInt32());
        await ApproveAsync(anne, assignment, students[1]);
        Assert.Equal(4, Steps(await DictationAsync(anne)));
    }

    [Fact]
    public async Task ClassroomGuide_FollowsTheClassThatIsTheFurthestAlong_NotTheExample()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        await CreateExampleAsync(anne);
        Assert.Equal(0, Steps(await ClassroomAsync(anne)));
        await anne.CreateAsync("/api/classrooms", new { name = "CM1 B", level = "CM1" });
        Assert.Equal(1, Steps(await ClassroomAsync(anne)));
        var (classroom, assignment, students) = await anne.ClassAsync();
        await anne.CreateAsync("/api/classrooms", new { name = "CM2", level = "CM2" });
        var guide = await ClassroomAsync(anne);
        Assert.Equal(2, Steps(guide));
        Assert.Equal(classroom, Followed(guide).GetProperty("id").GetInt32());

        app.MainReader.Lines = ["Le chat dort."];
        (await anne.SendPageAsync(assignment, students[0], SchoolRequests.Jpeg)).EnsureSuccessStatusCode();
        await app.ReadNextAsync();
        await CheckAsync(anne, assignment, students[0]);
        await ApproveAsync(anne, assignment, students[0]);
        Assert.Equal(3, Steps(await ClassroomAsync(anne)));
    }

    [Fact]
    public async Task HiddenGuide_StaysHidden_WithoutTheOther()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        (await anne.DeleteAsync("/api/guides/classroom")).EnsureSuccessStatusCode();
        (await anne.DeleteAsync("/api/guides/classroom")).EnsureSuccessStatusCode();
        Assert.True((await ClassroomAsync(anne)).GetProperty("isHidden").GetBoolean());
        Assert.False((await DictationAsync(anne)).GetProperty("isHidden").GetBoolean());
    }

    [Fact]
    public async Task Example_IsGradedWithoutAnyCredit()
    {
        using var app = new SchoolApp();
        app.MainReader.Failure = app.Classifier.Failure = new InvalidOperationException("The example must not call the AI.");
        using var anne = await app.TeacherAsync("anne@ecole.test");
        await CreateExampleAsync(anne);
        var guide = await DictationAsync(anne);
        Assert.Equal(2, Steps(guide));
        Assert.True(Followed(guide).GetProperty("isExample").GetBoolean());
        var assignment = Followed(guide).GetProperty("assignmentId").GetInt32();
        var copies = (await anne.JsonAsync($"/api/assignments/{assignment}")).GetProperty("copies").EnumerateArray().ToList();
        Assert.Equal(["Bernard", "Colin", "Petit"], [.. copies.Select(c => c.GetProperty("lastName").GetString()!)]);

        var scores = new List<decimal>();
        foreach (var student in copies.Select(c => c.GetProperty("studentId").GetInt32()))
        {
            await CheckAsync(anne, assignment, student);
            var grading = await ApproveAsync(anne, assignment, student);
            scores.Add(grading.GetProperty("score").GetDecimal());
            Assert.Empty(grading.GetProperty("words").EnumerateArray()
                .Where(w => w.GetProperty("mistake") is { ValueKind: JsonValueKind.Object } mistake && mistake.GetProperty("category").ValueKind == JsonValueKind.Null)
                .Select(w => w.GetProperty("written").GetString()));
        }

        // Three, three and ten mistakes out of thirty words.
        Assert.Equal([18m, 18m, 13.3m], scores);
        Assert.False(await app.ReadNextAsync());
        Assert.Equal(1000, (await anne.JsonAsync("/api/credits")).GetProperty("remaining").GetInt32());
        Assert.Equal(4, Steps(await DictationAsync(anne)));
    }

    [Fact]
    public async Task Example_ShowsPhotos_WithADoubtfulWordOnEach()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        await CreateExampleAsync(anne);
        foreach (var page in await ExamplePagesAsync(anne))
        {
            var image = await anne.GetAsync($"/api/pages/{page}/image");
            Assert.Equal("image/jpeg", image.Content.Headers.ContentType!.MediaType);
            Assert.True((await image.Content.ReadAsByteArrayAsync()).Length > 50_000);
            var words = (await anne.JsonAsync($"/api/pages/{page}/reading")).GetProperty("lines").EnumerateArray().SelectMany(l => l.EnumerateArray()).ToList();
            Assert.Single(words, w => w.GetProperty("isDoubtful").GetBoolean());
            Assert.All(words, w => Assert.InRange(w.GetProperty("place").GetProperty("width").GetDouble(), 0.01, 0.3));
        }
    }

    [Fact]
    public async Task Example_StaysOutOfTheWorkAndTheResults()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        await CreateExampleAsync(anne);
        var home = await anne.JsonAsync("/api/home");
        Assert.Empty(home.GetProperty("tasks").EnumerateArray());
        Assert.Empty(home.GetProperty("classrooms").EnumerateArray());
        Assert.False(home.GetProperty("hasCopies").GetBoolean());
    }

    [Fact]
    public async Task Example_CannotReceiveRealWork()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        await CreateExampleAsync(anne);
        var classroom = Assert.Single((await anne.JsonAsync("/api/classrooms")).EnumerateArray());
        var id = classroom.GetProperty("id").GetInt32();
        var assignment = (await anne.JsonAsync("/api/assignments"))[0].GetProperty("id").GetInt32();
        var student = (await anne.JsonAsync($"/api/students?classroomId={id}"))[0].GetProperty("id").GetInt32();
        Assert.True(classroom.GetProperty("isExample").GetBoolean());

        HttpResponseMessage[] refused =
        [
            await anne.PutAsJsonAsync($"/api/classrooms/{id}", new { name = "CE2 A", level = "CE2" }),
            await anne.DeleteAsync($"/api/classrooms/{id}"),
            await anne.PostAsJsonAsync($"/api/classrooms/{id}/students", new[] { new { firstName = "Zoé", lastName = "Roux" } }),
            await anne.PostAsJsonAsync("/api/assignments", new { title = "Dictée 1", kind = "Dictation", givenOn = "2026-12-01", maxScore = 20, classroomId = id }),
            await anne.PutAsJsonAsync($"/api/assignments/{assignment}", new { title = "Maths", kind = "Maths", givenOn = "2026-12-01", maxScore = 20, classroomId = id }),
            await anne.SendPageAsync(assignment, student, SchoolRequests.Jpeg),
            await anne.SendPhotoAsync($"/api/assignments/{assignment}/pages")
        ];
        Assert.All(refused, r => Assert.Equal(HttpStatusCode.Conflict, r.StatusCode));
    }

    [Fact]
    public async Task Example_IsRemovedWithItsPhotos_AndLeavesTheRest()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var (_, assignment, students) = await anne.ClassAsync();
        (await anne.SendPageAsync(assignment, students[0], SchoolRequests.Jpeg)).EnsureSuccessStatusCode();
        await CreateExampleAsync(anne);
        await CreateExampleAsync(anne);
        Assert.Equal(4, Directory.GetFiles(app.StoragePath).Length);

        (await anne.DeleteAsync("/api/guides/example")).EnsureSuccessStatusCode();
        (await anne.DeleteAsync("/api/guides/example")).EnsureSuccessStatusCode();

        Assert.Single(Directory.GetFiles(app.StoragePath));
        Assert.Equal(assignment, Assert.Single((await anne.JsonAsync("/api/assignments")).EnumerateArray()).GetProperty("id").GetInt32());
        Assert.Equal(2, (await anne.JsonAsync("/api/students")).GetArrayLength());
    }

    [Fact]
    public async Task Example_IsHiddenFromTheHead_AndDoesNotKeepTheAccountFromBeingDeleted()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        await CreateExampleAsync(anne);
        var page = (await ExamplePagesAsync(anne))[0];
        using var head = await app.ClientAsync(SchoolApp.AdminEmail);
        Assert.Empty((await head.JsonAsync("/api/classrooms")).EnumerateArray());
        Assert.Equal(HttpStatusCode.NotFound, (await head.GetAsync($"/api/pages/{page}/image")).StatusCode);
        Assert.All((await head.JsonAsync("/api/teachers")).EnumerateArray(), t => Assert.Equal(0, t.GetProperty("classrooms").GetInt32()));

        (await head.DeleteAsync($"/api/teachers/{await anne.IdAsync()}")).EnsureSuccessStatusCode();
        Assert.Empty(Directory.GetFiles(app.StoragePath));
    }

    [Theory]
    [InlineData("GET", "/api/guides")]
    [InlineData("DELETE", "/api/guides/dictation")]
    [InlineData("POST", "/api/guides/example")]
    [InlineData("DELETE", "/api/guides/example")]
    public async Task Guides_WithoutASession_AreRefused(string method, string path)
    {
        using var app = new SchoolApp();
        using var visitor = await app.ClientAsync();
        using var request = new HttpRequestMessage(new(method), path);
        Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.SendAsync(request)).StatusCode);
    }

    private static async Task<JsonElement> DictationAsync(HttpClient teacher) => (await teacher.JsonAsync("/api/guides")).GetProperty("dictation");

    private static async Task<JsonElement> ClassroomAsync(HttpClient teacher) => (await teacher.JsonAsync("/api/guides")).GetProperty("classroom");

    private static int Steps(JsonElement guide) => guide.GetProperty("stepsDone").GetInt32();

    private static JsonElement Followed(JsonElement guide) => guide.GetProperty("followed");

    private static async Task CreateExampleAsync(HttpClient teacher) => (await teacher.PostAsync("/api/guides/example", null)).EnsureSuccessStatusCode();

    private static async Task<int[]> ExamplePagesAsync(HttpClient teacher)
    {
        var assignment = Followed(await DictationAsync(teacher)).GetProperty("assignmentId").GetInt32();
        return [.. (await teacher.JsonAsync($"/api/assignments/{assignment}")).GetProperty("copies").EnumerateArray().Select(c => c.GetProperty("pageIds")[0].GetInt32())];
    }

    /// <summary>Approves the text read on a copy as it is.</summary>
    private static async Task CheckAsync(HttpClient teacher, int assignment, int student)
    {
        var page = (await teacher.JsonAsync($"/api/assignments/{assignment}")).GetProperty("copies").EnumerateArray()
            .Single(c => c.GetProperty("studentId").GetInt32() == student).GetProperty("pageIds")[0].GetInt32();
        var lines = (await teacher.JsonAsync($"/api/pages/{page}/reading")).GetProperty("lines").EnumerateArray()
            .Select(l => l.EnumerateArray().Select(w => new { text = w.GetProperty("text").GetString(), isSetAside = w.GetProperty("isSetAside").GetBoolean() }));
        (await teacher.PutAsJsonAsync($"/api/pages/{page}/reading", new { isChecked = true, lines })).EnsureSuccessStatusCode();
    }

    private static async Task<JsonElement> ApproveAsync(HttpClient teacher, int assignment, int student)
    {
        var address = $"/api/assignments/{assignment}/students/{student}/grading";
        (await teacher.PostAsync(address, null)).EnsureSuccessStatusCode();
        (await teacher.PostAsync($"{address}/categories", null)).EnsureSuccessStatusCode();
        var approved = await teacher.PutAsync($"{address}/approval", null);
        approved.EnsureSuccessStatusCode();
        return await approved.Content.ReadFromJsonAsync<JsonElement>();
    }
}
