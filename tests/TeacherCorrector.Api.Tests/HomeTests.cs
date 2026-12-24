using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace TeacherCorrector.Api.Tests;

/// <summary>What the first screen and the page of a class show.</summary>
public sealed class HomeTests
{
    [Fact]
    public async Task Home_OfANewTeacher_IsEmpty()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var home = await anne.JsonAsync("/api/home");
        Assert.Empty(home.GetProperty("tasks").EnumerateArray());
        Assert.Empty(home.GetProperty("classrooms").EnumerateArray());
        Assert.False(home.GetProperty("hasCopies").GetBoolean());
    }

    [Fact]
    public async Task Home_ShowsEachCopy_UnderWhatItIsWaitingFor()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var (_, assignment, students) = await anne.ClassAsync();
        Assert.Equal(["Send 2"], await TasksAsync(anne));

        // Being read, then to be checked, then to be graded, then nothing.
        app.MainReader.Lines = ["Le cha dort."];
        (await anne.SendPageAsync(assignment, students[0], SchoolRequests.Jpeg)).EnsureSuccessStatusCode();
        Assert.Equal(["Send 1"], await TasksAsync(anne));
        Assert.Equal(1, (await anne.JsonAsync("/api/home")).GetProperty("copiesBeingRead").GetInt32());
        await app.ReadNextAsync();
        Assert.Equal(["Check 1", "Send 1"], await TasksAsync(anne));
        await CheckAsync(anne, assignment, students[0], "Le cha dort.");
        var home = await anne.JsonAsync("/api/home");
        Assert.Equal(["Grade 1", "Send 1"], Tasks(home));
        Assert.Equal(students[0], home.GetProperty("tasks")[0].GetProperty("studentId").GetInt32());
        Assert.Equal(JsonValueKind.Null, home.GetProperty("tasks")[1].GetProperty("studentId").ValueKind);
        await GradeAsync(anne, assignment, students[0]);
        Assert.Equal(["Grade 1", "Send 1"], await TasksAsync(anne));
        await ApproveAsync(anne, assignment, students[0]);
        Assert.Equal(["Send 1"], await TasksAsync(anne));

        // A copy without a name stands for a missing one. A copy that cannot be read says so.
        (await anne.SendPhotoAsync($"/api/assignments/{assignment}/pages")).EnsureSuccessStatusCode();
        await app.ReadNextAsync();
        Assert.Equal(["Assign 1"], await TasksAsync(anne));
        Assert.True((await anne.JsonAsync("/api/home")).GetProperty("hasCopies").GetBoolean());
    }

    [Fact]
    public async Task Home_OnlyExpectsTheCopiesOfTheLastAssignmentOfAClass()
    {
        using var app = new SchoolApp();
        app.Clock.MoveTo(new(2026, 12, 10, 8, 0, 0, TimeSpan.Zero));
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var (classroom, _, _) = await anne.ClassAsync();
        var latest = await CreateDictationAsync(anne, classroom, "2026-12-08");
        await CreateDictationAsync(anne, classroom, "2026-12-15");
        var task = Assert.Single((await anne.JsonAsync("/api/home")).GetProperty("tasks").EnumerateArray());
        Assert.Equal(latest, task.GetProperty("assignmentId").GetInt32());
        Assert.Equal(2, task.GetProperty("copies").GetInt32());
    }

    [Fact]
    public async Task Home_OpensTheMostRecentAssignment_AndCountsTheOthers()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var (classroom, first, students) = await anne.ClassAsync();
        var second = await CreateDictationAsync(anne, classroom, "2026-12-08");
        app.MainReader.Lines = ["Le chat dort."];
        foreach (var (assignment, student) in new[] { (first, students[0]), (first, students[1]), (second, students[1]) })
        {
            (await anne.SendPageAsync(assignment, student, SchoolRequests.Jpeg)).EnsureSuccessStatusCode();
            await app.ReadNextAsync();
        }

        var task = (await anne.JsonAsync("/api/home")).GetProperty("tasks")[0];
        Assert.Equal("Check", task.GetProperty("kind").GetString());
        Assert.Equal(3, task.GetProperty("copies").GetInt32());
        Assert.Equal(second, task.GetProperty("assignmentId").GetInt32());
        Assert.Equal(students[1], task.GetProperty("studentId").GetInt32());
        Assert.Equal(1, task.GetProperty("otherAssignments").GetInt32());
    }

    [Fact]
    public async Task Home_OfTheHead_ShowsTheClassesOfTheSchool_ButNotTheWorkOfItsTeachers()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        await anne.ClassAsync();
        using var paul = await app.TeacherAsync("paul@ecole.test");
        using var head = await app.ClientAsync(SchoolApp.AdminEmail);

        var seenByHead = await head.JsonAsync("/api/home");
        Assert.Empty(Tasks(seenByHead));
        Assert.False(Assert.Single(seenByHead.GetProperty("classrooms").EnumerateArray()).GetProperty("isMine").GetBoolean());
        var seenByPaul = await paul.JsonAsync("/api/home");
        Assert.Empty(Tasks(seenByPaul));
        Assert.Empty(seenByPaul.GetProperty("classrooms").EnumerateArray());
        Assert.True((await anne.JsonAsync("/api/home")).GetProperty("classrooms")[0].GetProperty("isMine").GetBoolean());
    }

    [Fact]
    public async Task ClassDashboard_RestsOnApprovedScores_OutOf20()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var (classroom, first, students) = await anne.ClassAsync();
        var second = await CreateDictationAsync(anne, classroom, "2026-12-08", maxScore: 10);
        await GradedCopyAsync(app, anne, first, students[0], "Le cha dort.");
        await GradedCopyAsync(app, anne, first, students[1], "Le chat dort.");
        await GradedCopyAsync(app, anne, second, students[0], "Le cha dor.", approve: false);
        await GradedCopyAsync(app, anne, second, students[1], "Le cha dort.");

        var dashboard = await anne.JsonAsync($"/api/classrooms/{classroom}/dashboard");

        Assert.Equal(2, dashboard.GetProperty("gradedDictations").GetInt32());
        // 13.3 and 20, then 13.3 alone although the dictation is out of 10: a proposed score does not count.
        Assert.Equal([16.7m, 13.3m], [.. dashboard.GetProperty("dictations").EnumerateArray().Select(d => d.GetProperty("average").GetDecimal())]);
        var mistake = Assert.Single(dashboard.GetProperty("mistakes").EnumerateArray());
        Assert.Equal("Homophone", mistake.GetProperty("category").GetString());
        Assert.Equal(2, mistake.GetProperty("count").GetInt32());

        var (zoe, adam) = (dashboard.GetProperty("students")[0], dashboard.GetProperty("students")[1]);
        Assert.Equal(JsonValueKind.Null, zoe.GetProperty("latest").ValueKind);
        Assert.Equal(13.3m, zoe.GetProperty("average").GetDecimal());
        Assert.Equal(13.3m, adam.GetProperty("latest").GetDecimal());
        Assert.Equal(16.7m, adam.GetProperty("average").GetDecimal());
        Assert.Equal("Homophone", adam.GetProperty("frequentMistake").GetString());

        var averages = (await anne.JsonAsync("/api/home")).GetProperty("classrooms")[0].GetProperty("averages");
        Assert.Equal(dashboard.GetProperty("dictations").GetRawText(), averages.GetRawText());
    }

    [Fact]
    public async Task Dictation_ResultsFollowEachApprovedScore()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var (classroom, _, students) = await anne.ClassAsync();
        var dictation = await CreateDictationAsync(anne, classroom, "2026-12-08", maxScore: 10);
        await GradedCopyAsync(app, anne, dictation, students[0], "Le cha dort.", approve: false);
        await GradedCopyAsync(app, anne, dictation, students[1], "Le chat dort.", approve: false);
        Assert.Equal(JsonValueKind.Null, (await ResultsAsync()).ValueKind);

        // On the scale of the dictation, while the class is followed out of 20.
        await ApproveAsync(anne, dictation, students[0]);
        var first = await ResultsAsync();
        Assert.Equal((6.7m, 1), (first.GetProperty("average").GetDecimal(), first.GetProperty("copies").GetInt32()));
        Assert.Equal("Homophone", Assert.Single(first.GetProperty("mistakes").EnumerateArray()).GetProperty("category").GetString());
        var average = (await anne.JsonAsync($"/api/classrooms/{classroom}/dashboard")).GetProperty("dictations")[0];
        Assert.Equal((13.3m, 1, 2), (average.GetProperty("average").GetDecimal(), average.GetProperty("copies").GetInt32(), average.GetProperty("received").GetInt32()));

        // 6.7 and 10.
        await ApproveAsync(anne, dictation, students[1]);
        var both = await ResultsAsync();
        Assert.Equal((8.4m, 2), (both.GetProperty("average").GetDecimal(), both.GetProperty("copies").GetInt32()));

        (await anne.DeleteAsync($"{Grading(dictation, students[0])}/approval")).EnsureSuccessStatusCode();
        var reopened = await ResultsAsync();
        Assert.Equal((10m, 1), (reopened.GetProperty("average").GetDecimal(), reopened.GetProperty("copies").GetInt32()));
        Assert.Empty(reopened.GetProperty("mistakes").EnumerateArray());

        async Task<JsonElement> ResultsAsync() => (await anne.JsonAsync($"/api/assignments/{dictation}")).GetProperty("results");
    }

    [Fact]
    public async Task ClassDashboard_LeavesOutTheMistakesThatDoNotCount()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var (classroom, assignment, students) = await anne.ClassAsync();
        await GradedCopyAsync(app, anne, assignment, students[0], "Le cha dort.", approve: false);
        (await anne.PutAsJsonAsync(Grading(assignment, students[0]), new { length = 3, hasCareBonus = false, mistakes = new[] { new { position = 1, category = "Homophone", isCounted = false } } })).EnsureSuccessStatusCode();
        await ApproveAsync(anne, assignment, students[0]);
        var dashboard = await anne.JsonAsync($"/api/classrooms/{classroom}/dashboard");
        Assert.Empty(dashboard.GetProperty("mistakes").EnumerateArray());
        Assert.Equal(JsonValueKind.Null, dashboard.GetProperty("students")[0].GetProperty("frequentMistake").ValueKind);
    }

    [Fact]
    public async Task ClassDashboard_KeepsTheFiveLastDictations()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var (classroom, first, students) = await anne.ClassAsync();
        await GradedCopyAsync(app, anne, first, students[0], "Le cha dort.");
        for (var day = 2; day <= 6; day++) await GradedCopyAsync(app, anne, await CreateDictationAsync(anne, classroom, $"2026-12-0{day}"), students[0], "Le chat dort.");

        var dashboard = await anne.JsonAsync($"/api/classrooms/{classroom}/dashboard");

        Assert.Equal(6, dashboard.GetProperty("gradedDictations").GetInt32());
        Assert.Equal(["2026-12-02", "2026-12-03", "2026-12-04", "2026-12-05", "2026-12-06"],
            [.. dashboard.GetProperty("dictations").EnumerateArray().Select(d => d.GetProperty("givenOn").GetString()!)]);
        Assert.Empty(dashboard.GetProperty("mistakes").EnumerateArray());
    }

    [Fact]
    public async Task ClassDashboard_WithoutASession_OrOfAnotherTeacher_IsRefused()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var (classroom, _, _) = await anne.ClassAsync();
        using var visitor = await app.ClientAsync();
        using var paul = await app.TeacherAsync("paul@ecole.test");
        using var head = await app.ClientAsync(SchoolApp.AdminEmail);
        Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.GetAsync($"/api/classrooms/{classroom}/dashboard")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await paul.GetAsync($"/api/classrooms/{classroom}/dashboard")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await head.GetAsync($"/api/classrooms/{classroom}/dashboard")).StatusCode);
    }

    private static async Task<string[]> TasksAsync(HttpClient teacher) => Tasks(await teacher.JsonAsync("/api/home"));

    private static string[] Tasks(JsonElement home) =>
        [.. home.GetProperty("tasks").EnumerateArray().Select(t => $"{t.GetProperty("kind").GetString()} {t.GetProperty("copies").GetInt32()}")];

    private static Task<int> CreateDictationAsync(HttpClient teacher, int classroomId, string givenOn, int maxScore = 20) =>
        teacher.CreateAsync("/api/assignments", new { title = $"Dictée du {givenOn}", kind = "Dictation", givenOn, referenceText = "Le chat dort.", maxScore, classroomId });

    /// <summary>A copy sent, read, checked then graded.</summary>
    private static async Task GradedCopyAsync(SchoolApp app, HttpClient teacher, int assignment, int student, string text, bool approve = true)
    {
        app.MainReader.Lines = [text];
        (await teacher.SendPageAsync(assignment, student, SchoolRequests.Jpeg)).EnsureSuccessStatusCode();
        await app.ReadNextAsync();
        await CheckAsync(teacher, assignment, student, text);
        await GradeAsync(teacher, assignment, student);
        if (approve) await ApproveAsync(teacher, assignment, student);
    }

    private static async Task CheckAsync(HttpClient teacher, int assignment, int student, string text)
    {
        var page = (await teacher.JsonAsync($"/api/assignments/{assignment}")).GetProperty("copies").EnumerateArray()
            .Single(c => c.GetProperty("studentId").GetInt32() == student).GetProperty("pageIds")[0].GetInt32();
        (await teacher.PutAsJsonAsync($"/api/pages/{page}/reading", new { isChecked = true, lines = new[] { text.Split(' ').Select(w => new { text = w }) } })).EnsureSuccessStatusCode();
    }

    private static async Task GradeAsync(HttpClient teacher, int assignment, int student)
    {
        (await teacher.PostAsync(Grading(assignment, student), null)).EnsureSuccessStatusCode();
        (await teacher.PostAsync($"{Grading(assignment, student)}/categories", null)).EnsureSuccessStatusCode();
    }

    private static async Task ApproveAsync(HttpClient teacher, int assignment, int student) =>
        (await teacher.PutAsync($"{Grading(assignment, student)}/approval", null)).EnsureSuccessStatusCode();

    private static string Grading(int assignment, int student) => $"/api/assignments/{assignment}/students/{student}/grading";
}
