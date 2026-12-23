using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace TeacherCorrector.Api.Tests;

public sealed class GradingTests
{
    [Fact]
    public async Task CheckedCopy_ReceivesAGrading_ThatTheTeacherChanges()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var copy = await CheckedCopyAsync(app, anne, "Le cha dort.");

        var grading = await GradingAsync(await ProposeAsync(anne, copy));
        Assert.Null(Category(grading, 1));
        Assert.Equal("Homophone", Category(await GradingAsync(await ClassifyAsync(anne, copy)), 1));
        Assert.Equal(13.3m, grading.GetProperty("score").GetDecimal());
        Assert.Equal(13.3m, await ScoreAsync(anne, copy));

        var saved = await GradingAsync(await SaveAsync(anne, copy, 3, false, new { position = 1, category = "Spelling", isCounted = false }));
        Assert.Equal(20m, saved.GetProperty("score").GetDecimal());

        foreach (var again in new[] { await ProposeAsync(anne, copy), await ClassifyAsync(anne, copy) })
        {
            var kept = await GradingAsync(again);
            Assert.Equal("Spelling", Category(kept, 1));
            Assert.False(kept.GetProperty("words")[1].GetProperty("mistake").GetProperty("isCounted").GetBoolean());
        }
    }

    [Fact]
    public async Task GradedWords_TellWhereTheyAreOnThePhoto_EvenAfterAChange()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var copy = await CheckedCopyAsync(app, anne, "Le cha");
        var words = new object[] { new { text = "Le" }, new { text = "cha", place = new { left = 0.1, top = 0.2, width = 0.3, height = 0.05 } } };
        (await anne.PutAsJsonAsync($"/api/pages/{copy.Page}/reading", new { isChecked = true, lines = new[] { words } })).EnsureSuccessStatusCode();
        await ProposeAsync(anne, copy);

        var graded = (await GradingAsync(await SaveAsync(anne, copy, 3, true))).GetProperty("words");

        Assert.Equal(copy.Page, graded[1].GetProperty("spot").GetProperty("pageId").GetInt32());
        Assert.Equal(0.3, graded[1].GetProperty("spot").GetProperty("place").GetProperty("width").GetDouble());
        Assert.Equal(copy.Page, graded[0].GetProperty("spot").GetProperty("pageId").GetInt32());
        Assert.Equal(JsonValueKind.Null, graded[0].GetProperty("spot").GetProperty("place").ValueKind);
        Assert.Equal(JsonValueKind.Null, graded[2].GetProperty("spot").ValueKind);
    }

    [Fact]
    public async Task LengthAndCare_ChangeTheScore()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var copy = await CheckedCopyAsync(app, anne, "Le cha dor.");
        await ProposeAsync(anne, copy);
        Assert.Equal(10m, (await GradingAsync(await SaveAsync(anne, copy, 2, false))).GetProperty("score").GetDecimal());
        Assert.Equal(20m, (await GradingAsync(await SaveAsync(anne, copy, 2, true))).GetProperty("score").GetDecimal());
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(4, 1)]
    [InlineData(3, 0)]
    [InlineData(3, 99)]
    public async Task ImpossibleLengthOrMistake_IsRefused(int length, int position)
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var copy = await CheckedCopyAsync(app, anne, "Le cha dort.");
        await ProposeAsync(anne, copy);
        Assert.Equal(HttpStatusCode.BadRequest, (await SaveAsync(anne, copy, length, false, new { position, category = "Spelling", isCounted = false })).StatusCode);
    }

    [Fact]
    public async Task ChoiceMadeWhileTheModelAnswers_IsKept()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var copy = await CheckedCopyAsync(app, anne, "Le cha dor.");
        await ProposeAsync(anne, copy);
        app.Classifier.Meanwhile = async () => await SaveAsync(anne, copy, 2, true, new { position = 1, category = "Agreement", isCounted = false });

        var grading = await GradingAsync(await ClassifyAsync(anne, copy));
        Assert.Equal(("Agreement", "Homophone"), (Category(grading, 1), Category(grading, 2)));
        Assert.Equal(2, grading.GetProperty("length").GetInt32());
        Assert.Equal(20m, grading.GetProperty("score").GetDecimal());
    }

    [Fact]
    public async Task WithoutTheChatModel_TheScoreIsTheSame_AndTheCategoriesComeLater()
    {
        using var app = new SchoolApp();
        app.Classifier.Failure = new HttpRequestException("over the quota");
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var copy = await CheckedCopyAsync(app, anne, "Le cha dort.");

        await ProposeAsync(anne, copy);
        var grading = await GradingAsync(await ClassifyAsync(anne, copy));
        Assert.Null(Category(grading, 1));
        Assert.Equal(13.3m, grading.GetProperty("score").GetDecimal());

        app.Classifier.Failure = null;
        Assert.Equal("Homophone", Category(await GradingAsync(await ClassifyAsync(anne, copy)), 1));
    }

    [Fact]
    public async Task Copy_NotChecked_OrAboutAnotherText_IsNotGraded()
    {
        using var app = new SchoolApp();
        app.MainReader.Lines = ["Le chat dort."];
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var (_, assignment, students) = await anne.ClassAsync();
        (await anne.SendPageAsync(assignment, students[0], SchoolRequests.Jpeg)).EnsureSuccessStatusCode();
        await app.ReadNextAsync();
        Assert.Equal(HttpStatusCode.Conflict, (await ProposeAsync(anne, new(assignment, students[0], 1))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await ProposeAsync(anne, new(assignment, students[1], 1))).StatusCode);

        var copy = new GradedCopy(assignment, students[0], await PageAsync(anne, assignment));
        await CheckAsync(anne, copy.Page, "12345");
        Assert.Equal(HttpStatusCode.Conflict, (await ProposeAsync(anne, copy)).StatusCode);
    }

    [Fact]
    public async Task Grading_OfATextThatChanged_IsForgotten()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var copy = await CheckedCopyAsync(app, anne, "Le cha dort.");
        await ProposeAsync(anne, copy);

        await CheckAsync(anne, copy.Page, "Le cha dort.");
        Assert.Equal(13.3m, await ScoreAsync(anne, copy));
        await CheckAsync(anne, copy.Page, "Le chat dort.");
        Assert.Null(await ScoreAsync(anne, copy));
        Assert.Equal(HttpStatusCode.Conflict, (await SaveAsync(anne, copy, 3, false)).StatusCode);

        await ProposeAsync(anne, copy);
        Assert.Equal(20m, await ScoreAsync(anne, copy));
        (await ChangeAssignmentAsync(anne, copy, "Dictée 1", "Le chat mange.", 20)).EnsureSuccessStatusCode();
        Assert.Null(await ScoreAsync(anne, copy));
    }

    [Fact]
    public async Task WordReadWrong_IsCorrectedInTheGrading_AndTheOtherChoicesAreKept()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var copy = await CheckedCopyAsync(app, anne, "Le cha dor.");
        var words = new object[] { new { text = "Le" }, new { text = "cha", alternative = "chat", wasDoubtful = true }, new { text = "dor." } };
        (await anne.PutAsJsonAsync($"/api/pages/{copy.Page}/reading", new { isChecked = true, lines = new[] { words } })).EnsureSuccessStatusCode();
        var reading = (await GradingAsync(await ProposeAsync(anne, copy))).GetProperty("words")[1].GetProperty("reading");
        Assert.True(reading.GetProperty("isUncertain").GetBoolean());
        Assert.Equal("chat", reading.GetProperty("alternative").GetString());
        await SaveAsync(anne, copy, 3, true, new { position = 2, category = "Conjugation", isCounted = true });

        // Two words for one: those that follow move, with what the teacher chose for them.
        var split = await GradingAsync(await RewriteAsync(anne, copy, 1, "gros chat", "cha"));
        Assert.Equal(["Le", "gros", "chat", "dor", "."], split.GetProperty("words").EnumerateArray().Select(w => w.GetProperty("written").GetString()));
        Assert.Equal("Conjugation", Category(split, 3));
        Assert.True(split.GetProperty("hasCareBonus").GetBoolean());

        await SaveAsync(anne, copy, 3, false, new { position = 1, category = "Agreement", isCounted = false });
        var corrected = await GradingAsync(await RewriteAsync(anne, copy, 3, "dort.", "dor."));
        Assert.Equal("Agreement", Category(corrected, 1));
        Assert.False(corrected.GetProperty("words")[1].GetProperty("mistake").GetProperty("isCounted").GetBoolean());
        Assert.Equal(20m, corrected.GetProperty("score").GetDecimal());

        var page = await anne.JsonAsync($"/api/pages/{copy.Page}/reading");
        Assert.Equal("Checked", page.GetProperty("status").GetString());
        Assert.Equal(["Le", "gros", "chat", "dort."], page.GetProperty("lines")[0].EnumerateArray().Select(w => w.GetProperty("text").GetString()));
        Assert.True(page.GetProperty("lines")[0][2].GetProperty("wasDoubtful").GetBoolean());
    }

    [Fact]
    public async Task WordThatMovedOrIsMissing_OrInAnApprovedScore_IsNotCorrected()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var copy = await CheckedCopyAsync(app, anne, "Le cha");
        await ProposeAsync(anne, copy);
        foreach (var (position, former) in new[] { (1, "chat"), (2, "dort"), (-1, "Le"), (99, "Le") })
            Assert.Equal(HttpStatusCode.Conflict, (await RewriteAsync(anne, copy, position, "chat", former)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await RewriteAsync(anne, copy, 1, new string('a', 101), "cha")).StatusCode);

        await ApproveAsync(anne, copy);
        Assert.Equal(HttpStatusCode.Conflict, (await RewriteAsync(anne, copy, 1, "chat", "cha")).StatusCode);
        await ReopenAsync(anne, copy);
        (await RewriteAsync(anne, copy, 1, "chat", "cha")).EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task Grading_WhenAPageIsAddedOrRemoved_IsForgotten()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var copy = await CheckedCopyAsync(app, anne, "Le cha");
        await ProposeAsync(anne, copy);

        app.MainReader.Lines = ["dort."];
        (await anne.SendPageAsync(copy.Assignment, copy.Student, SchoolRequests.Jpeg)).EnsureSuccessStatusCode();
        Assert.Null(await ScoreAsync(anne, copy));
        await app.ReadNextAsync();
        var second = (await anne.JsonAsync($"/api/assignments/{copy.Assignment}")).GetProperty("copies").EnumerateArray()
            .Single(c => c.GetProperty("studentId").GetInt32() == copy.Student).GetProperty("pageIds")[1].GetInt32();
        await CheckAsync(anne, second, "dort.");
        Assert.Null(await ScoreAsync(anne, copy));
        var grading = await GradingAsync(await ProposeAsync(anne, copy));
        Assert.DoesNotContain(grading.GetProperty("words").EnumerateArray(), w => w.GetProperty("written").ValueKind == JsonValueKind.Null);

        (await anne.DeleteAsync($"/api/pages/{second}")).EnsureSuccessStatusCode();
        Assert.Null(await ScoreAsync(anne, copy));
    }

    [Fact]
    public async Task ApprovedScore_IsProtected_UntilItIsReopened()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var copy = await CheckedCopyAsync(app, anne, "Le cha dort.");
        Assert.Equal(HttpStatusCode.Conflict, (await ApproveAsync(anne, copy)).StatusCode);
        await ProposeAsync(anne, copy);
        Assert.True((await GradingAsync(await ApproveAsync(anne, copy))).GetProperty("isApproved").GetBoolean());

        Assert.Equal(HttpStatusCode.Conflict, (await SaveAsync(anne, copy, 2, true)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await SendTextAsync(anne, copy.Page, "Le chat dort.")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await anne.SendPageAsync(copy.Assignment, copy.Student, SchoolRequests.Jpeg)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await anne.DeleteAsync($"/api/pages/{copy.Page}")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await ChangeAssignmentAsync(anne, copy, "Dictée 1", "Le chat mange.", 20)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await ChangeAssignmentAsync(anne, copy, "Dictée 1", "Le chat dort.", 10)).StatusCode);

        // What the score does not rest on can still change, and the kinds of mistakes can still arrive.
        (await ChangeAssignmentAsync(anne, copy, "Dictée du lundi", "Le chat dort.", 20)).EnsureSuccessStatusCode();
        (await ClassifyAsync(anne, copy)).EnsureSuccessStatusCode();
        await CheckAsync(anne, copy.Page, "Le cha dort.");
        Assert.Equal(13.3m, await ScoreAsync(anne, copy));

        Assert.False((await GradingAsync(await ReopenAsync(anne, copy))).GetProperty("isApproved").GetBoolean());
        (await SaveAsync(anne, copy, 2, true)).EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task Grading_WithoutASession_OrOfAnotherTeachersCopy_IsRefused()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var copy = await CheckedCopyAsync(app, anne, "Le cha dort.");
        await ProposeAsync(anne, copy);
        using var visitor = await app.ClientAsync();
        Assert.Equal(HttpStatusCode.Unauthorized, (await ProposeAsync(visitor, copy)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await ClassifyAsync(visitor, copy)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await ApproveAsync(visitor, copy)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await ReopenAsync(visitor, copy)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await SaveAsync(visitor, copy, 3, false)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await RewriteAsync(visitor, copy, 1, "chat", "cha")).StatusCode);
        using var paul = await app.TeacherAsync("paul@ecole.test");
        Assert.Equal(HttpStatusCode.NotFound, (await ProposeAsync(paul, copy)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await ClassifyAsync(paul, copy)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await ApproveAsync(paul, copy)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await ReopenAsync(paul, copy)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SaveAsync(paul, copy, 3, false)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await RewriteAsync(paul, copy, 1, "chat", "cha")).StatusCode);
    }

    private static Task<HttpResponseMessage> ProposeAsync(HttpClient teacher, GradedCopy copy) => teacher.PostAsync(Address(copy), null);

    private static Task<HttpResponseMessage> ApproveAsync(HttpClient teacher, GradedCopy copy) => teacher.PutAsync($"{Address(copy)}/approval", null);

    private static Task<HttpResponseMessage> ReopenAsync(HttpClient teacher, GradedCopy copy) => teacher.DeleteAsync($"{Address(copy)}/approval");

    private static async Task<HttpResponseMessage> ChangeAssignmentAsync(HttpClient teacher, GradedCopy copy, string title, string referenceText, int maxScore)
    {
        var classroomId = (await teacher.JsonAsync($"/api/assignments/{copy.Assignment}")).GetProperty("assignment").GetProperty("classroomId").GetInt32();
        return await teacher.PutAsJsonAsync($"/api/assignments/{copy.Assignment}", new { title, kind = "Dictation", givenOn = "2026-12-01", referenceText, maxScore, classroomId });
    }

    private static Task<HttpResponseMessage> ClassifyAsync(HttpClient teacher, GradedCopy copy) => teacher.PostAsync($"{Address(copy)}/categories", null);

    private static string? Category(JsonElement grading, int position) =>
        grading.GetProperty("words")[position].GetProperty("mistake").GetProperty("category").GetString();

    private static Task<HttpResponseMessage> SaveAsync(HttpClient teacher, GradedCopy copy, int length, bool hasCareBonus, params object[] mistakes) =>
        teacher.PutAsJsonAsync(Address(copy), new { length, hasCareBonus, mistakes });

    private static Task<HttpResponseMessage> RewriteAsync(HttpClient teacher, GradedCopy copy, int position, string text, string formerText) =>
        teacher.PutAsJsonAsync($"{Address(copy)}/words/{position}", new { text, formerText });

    private static string Address(GradedCopy copy) => $"/api/assignments/{copy.Assignment}/students/{copy.Student}/grading";

    private static async Task<JsonElement> GradingAsync(HttpResponseMessage response)
    {
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    /// <summary>A one-page copy of the dictation "Le chat dort.", read then approved.</summary>
    private static async Task<GradedCopy> CheckedCopyAsync(SchoolApp app, HttpClient teacher, string text)
    {
        app.MainReader.Lines = [text];
        var (_, assignment, students) = await teacher.ClassAsync();
        (await teacher.SendPageAsync(assignment, students[0], SchoolRequests.Jpeg)).EnsureSuccessStatusCode();
        await app.ReadNextAsync();
        var page = await PageAsync(teacher, assignment);
        await CheckAsync(teacher, page, text);
        return new(assignment, students[0], page);
    }

    private static async Task CheckAsync(HttpClient teacher, int page, string text) => (await SendTextAsync(teacher, page, text)).EnsureSuccessStatusCode();

    private static Task<HttpResponseMessage> SendTextAsync(HttpClient teacher, int page, string text) =>
        teacher.PutAsJsonAsync($"/api/pages/{page}/reading", new { isChecked = true, lines = new[] { text.Split(' ').Select(w => new { text = w }) } });

    private static async Task<int> PageAsync(HttpClient teacher, int assignment) =>
        (await teacher.JsonAsync($"/api/assignments/{assignment}")).GetProperty("copies")[0].GetProperty("pageIds")[0].GetInt32();

    private static async Task<decimal?> ScoreAsync(HttpClient teacher, GradedCopy copy)
    {
        var score = (await teacher.JsonAsync($"/api/assignments/{copy.Assignment}")).GetProperty("copies")[0].GetProperty("score");
        return score.ValueKind == JsonValueKind.Null ? null : score.GetProperty("value").GetDecimal();
    }

    private sealed record GradedCopy(int Assignment, int Student, int Page);
}
