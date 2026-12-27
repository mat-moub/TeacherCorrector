using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using TeacherCorrector.Api.Reading;

namespace TeacherCorrector.Api.Tests;

/// <summary>The grading of a maths copy, from its proposal to the approved score.</summary>
public sealed class MathsGradingTests
{
    private const string Key = "Exercice 1\n1a) 3 + 1/4 = 13/4\n1b) 12/4 = 3\n1c*) 25 - 8 = 17";

    [Fact]
    public async Task Copy_IsGradedWithoutAnyCredit_ThenTheTeacherDecides()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var copy = await CheckedCopyAsync(app, anne, "3 + 1/4 = 13/4", "12/4 = 6/2", "25 - 8 = 18");
        var credits = (await anne.JsonAsync("/api/credits")).GetProperty("remaining").GetDecimal();

        var grading = await GradingAsync(await anne.PostAsync(copy.Address, null));
        Assert.Equal("Expected True|OtherForm |OtherResult False", Show(grading));
        Assert.Equal(3m, Score(grading));
        Assert.Equal(copy.Page, grading.GetProperty("questions")[0].GetProperty("spot").GetProperty("pageId").GetInt32());
        Assert.Equal(credits, (await anne.JsonAsync("/api/credits")).GetProperty("remaining").GetDecimal());

        Assert.Equal(HttpStatusCode.Conflict, (await anne.PutAsync($"{copy.Address}/approval", null)).StatusCode);
        var saved = await GradingAsync(await SaveAsync(anne, copy, true, ("1b", true)));
        Assert.Equal("Expected True|OtherForm True|OtherResult False", Show(saved));
        Assert.Equal(7m, Score(saved));
        Assert.Equal(7m, Score(await GradingAsync(await anne.PostAsync(copy.Address, null))));
        (await anne.PutAsync($"{copy.Address}/approval", null)).EnsureSuccessStatusCode();

        var detail = await anne.JsonAsync($"/api/assignments/{copy.Assignment}");
        Assert.Equal(7m, detail.GetProperty("copies").EnumerateArray().Select(c => c.GetProperty("score")).Single(s => s.ValueKind != JsonValueKind.Null).GetProperty("value").GetDecimal());
        Assert.Equal((7m, 1), (detail.GetProperty("results").GetProperty("average").GetDecimal(), detail.GetProperty("results").GetProperty("copies").GetInt32()));
    }

    [Fact]
    public async Task ApprovedScore_IsProtected_UntilItIsReopened()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var copy = await CheckedCopyAsync(app, anne, "3 + 1/4 = 13/4", "12/4 = 3", "25 - 8 = 17");
        await anne.PostAsync(copy.Address, null);
        (await anne.PutAsync($"{copy.Address}/approval", null)).EnsureSuccessStatusCode();

        HttpResponseMessage[] refused =
        [
            await SaveAsync(anne, copy, true),
            await anne.DeleteAsync(copy.Address),
            await SaveAssignmentAsync(anne, copy, Key, true),
            await SaveAssignmentAsync(anne, copy, Key + "\n1d) 1 + 1 = 2", false)
        ];
        Assert.All(refused, r => Assert.Equal(HttpStatusCode.Conflict, r.StatusCode));

        (await anne.DeleteAsync($"{copy.Address}/approval")).EnsureSuccessStatusCode();
        Assert.Equal(10m, Score(await GradingAsync(await SaveAsync(anne, copy, true))));
        (await anne.DeleteAsync(copy.Address)).EnsureSuccessStatusCode();
        Assert.Equal(9m, Score(await GradingAsync(await anne.PostAsync(copy.Address, null))));
    }

    [Fact]
    public async Task OptionalStars_LeaveTheScore_AndTheGradingStartsAnew()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var copy = await CheckedCopyAsync(app, anne, "3 + 1/4 = 13/4", "12/4 = 3", "25 - 8 = 18");
        Assert.Equal(6m, Score(await GradingAsync(await anne.PostAsync(copy.Address, null))));

        (await SaveAssignmentAsync(anne, copy, Key, true)).EnsureSuccessStatusCode();
        var grading = await GradingAsync(await anne.PostAsync(copy.Address, null));
        Assert.Equal((9m, 2), (Score(grading), grading.GetProperty("counted").GetInt32()));
        Assert.True((await anne.JsonAsync($"/api/assignments/{copy.Assignment}")).GetProperty("areStarsOptional").GetBoolean());
    }

    [Fact]
    public async Task Assignment_TellsItsQuestions()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var copy = await CheckedCopyAsync(app, anne, "3 + 1/4 = 13/4");
        (await SaveAssignmentAsync(anne, copy, "1a) 3 + 4 = 7\n1b*) 3 + 5 = 7", false)).EnsureSuccessStatusCode();
        var questions = (await anne.JsonAsync($"/api/assignments/{copy.Assignment}")).GetProperty("questions").EnumerateArray()
            .Select(q => (q.GetProperty("label").GetString(), q.GetProperty("isStarred").GetBoolean(), q.GetProperty("isDoubtful").GetBoolean()));
        Assert.Equal([("1a", false, false), ("1b", true, true)], questions);
    }

    [Theory]
    [InlineData("", false)]
    [InlineData("Exercice 1 : calcule.", false)]
    [InlineData("1a*) 3 + 1/4 = 13/4", true)]
    public async Task Copy_WithoutAnyQuestionToCount_IsNotGraded(string key, bool areStarsOptional)
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var copy = await CheckedCopyAsync(app, anne, "3 + 1/4 = 13/4");
        (await SaveAssignmentAsync(anne, copy, key, areStarsOptional)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Conflict, (await anne.PostAsync(copy.Address, null)).StatusCode);
    }

    [Fact]
    public async Task UnknownQuestion_OrGradingOfAnotherKind_IsRefused()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var copy = await CheckedCopyAsync(app, anne, "3 + 1/4 = 13/4");
        await anne.PostAsync(copy.Address, null);
        Assert.Equal(HttpStatusCode.BadRequest, (await SaveAsync(anne, copy, false, ("9z", true))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await anne.PostAsync(copy.Address.Replace("maths-grading", "grading", StringComparison.Ordinal), null)).StatusCode);
    }

    [Fact]
    public async Task Home_ShowsTheMathsCopiesToGrade()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var copy = await CheckedCopyAsync(app, anne, "3 + 1/4 = 13/4");
        var task = (await anne.JsonAsync("/api/home")).GetProperty("tasks").EnumerateArray().Single(t => t.GetProperty("kind").GetString() == "Grade");
        Assert.Equal(copy.Assignment, task.GetProperty("assignmentId").GetInt32());
    }

    [Fact]
    public async Task Grading_WithoutASession_OrOfAnotherTeachersCopy_IsRefused()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        using var paul = await app.TeacherAsync("paul@ecole.test");
        using var nobody = await app.ClientAsync();
        var copy = await CheckedCopyAsync(app, anne, "3 + 1/4 = 13/4");
        await anne.PostAsync(copy.Address, null);
        foreach (var (client, status) in new[] { (paul, HttpStatusCode.NotFound), (nobody, HttpStatusCode.Unauthorized) })
        {
            HttpResponseMessage[] refused =
            [
                await client.PostAsync(copy.Address, null), await SaveAsync(client, copy, true), await client.DeleteAsync(copy.Address),
                await client.PutAsync($"{copy.Address}/approval", null), await client.DeleteAsync($"{copy.Address}/approval")
            ];
            Assert.All(refused, r => Assert.Equal(status, r.StatusCode));
        }
    }

    [Fact]
    public async Task Copy_IsGradedAsSoonAsItIsRead_WithOnlyTheDoubtsThatMatter()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        app.MathsSecondReader.Lines = ["3 + 1/9 = 13/4", "12/4 = 5"];
        var copy = await ReadCopyAsync(app, anne, "3 + 1/4 = 13/4", "12/4 = 3");
        Assert.Equal(["Grade", "Send"], (await anne.JsonAsync("/api/home")).GetProperty("tasks").EnumerateArray().Select(t => t.GetProperty("kind").GetString()));

        var grading = await GradingAsync(await anne.PostAsync(copy.Address, null));
        Assert.Equal("Expected True|Expected |NotFound False", Show(grading));
        Assert.Equal("12/4 = 5", grading.GetProperty("questions")[1].GetProperty("otherReading").GetString());
        (await SaveAsync(anne, copy, false, ("1b", true))).EnsureSuccessStatusCode();
        (await anne.PutAsync($"{copy.Address}/approval", null)).EnsureSuccessStatusCode();
        Assert.Equal(1, (await anne.JsonAsync($"/api/assignments/{copy.Assignment}")).GetProperty("results").GetProperty("copies").GetInt32());

        // Looking at the text changes nothing. Changing it needs the score to be reopened.
        var address = $"/api/pages/{copy.Page}/reading";
        var lines = (await anne.JsonAsync(address)).GetProperty("lines");
        (await anne.PutAsJsonAsync(address, new { lines, isChecked = false })).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Conflict, (await anne.PutAsJsonAsync(address, new { lines = Array.Empty<object>(), isChecked = true })).StatusCode);
    }

    [Fact]
    public async Task Copy_NotReadYet_IsNotGraded()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var copy = await ReadCopyAsync(app, anne, "3 + 1/4 = 13/4");
        (await anne.SendPageAsync(copy.Assignment, copy.Student, SchoolRequests.Jpeg)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Conflict, (await anne.PostAsync(copy.Address, null)).StatusCode);
    }

    private static async Task<MathsCopy> CheckedCopyAsync(SchoolApp app, HttpClient teacher, params string[] answers)
    {
        app.MathsSecondReader.Lines = answers;
        var copy = await ReadCopyAsync(app, teacher, answers);
        var address = $"/api/pages/{copy.Page}/reading";
        var lines = (await teacher.JsonAsync(address)).GetProperty("lines");
        (await teacher.PutAsJsonAsync(address, new { lines, isChecked = true })).EnsureSuccessStatusCode();
        return copy;
    }

    private static async Task<MathsCopy> ReadCopyAsync(SchoolApp app, HttpClient teacher, params string[] answers)
    {
        app.MathsReader.Page = new(null, [.. answers.Select((text, i) => new MathsLine($"1{(char)('a' + i)}", text, true))]);
        var (classroom, _, students) = await teacher.ClassAsync();
        var assignment = await teacher.CreateAsync("/api/assignments", Assignment(classroom, Key, false));
        (await teacher.SendPageAsync(assignment, students[0], SchoolRequests.Jpeg)).EnsureSuccessStatusCode();
        await app.ReadNextAsync();
        var page = (await teacher.JsonAsync($"/api/assignments/{assignment}")).GetProperty("copies").EnumerateArray().SelectMany(c => c.GetProperty("pageIds").EnumerateArray()).Single().GetInt32();
        return new(classroom, assignment, students[0], page, $"/api/assignments/{assignment}/students/{students[0]}/maths-grading");
    }

    private static object Assignment(int classroom, string key, bool areStarsOptional) =>
        new { title = "Maths 1", kind = "Maths", givenOn = "2026-12-01", referenceText = key, maxScore = 10, classroomId = classroom, areStarsOptional };

    private static Task<HttpResponseMessage> SaveAssignmentAsync(HttpClient teacher, MathsCopy copy, string key, bool areStarsOptional) =>
        teacher.PutAsJsonAsync($"/api/assignments/{copy.Assignment}", Assignment(copy.Classroom, key, areStarsOptional));

    private static Task<HttpResponseMessage> SaveAsync(HttpClient teacher, MathsCopy copy, bool hasCareBonus, params (string Label, bool IsRight)[] questions) =>
        teacher.PutAsJsonAsync(copy.Address, new { hasCareBonus, questions = questions.Select(q => new { label = q.Label, isRight = q.IsRight }) });

    private static async Task<JsonElement> GradingAsync(HttpResponseMessage response)
    {
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static decimal Score(JsonElement grading) => grading.GetProperty("score").GetDecimal();

    private static string Show(JsonElement grading) =>
        string.Join('|', grading.GetProperty("questions").EnumerateArray().Select(q => $"{q.GetProperty("finding")} {q.GetProperty("isRight")}"));

    private sealed record MathsCopy(int Classroom, int Assignment, int Student, int Page, string Address);
}
