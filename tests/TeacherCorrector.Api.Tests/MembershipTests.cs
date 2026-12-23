using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using TeacherCorrector.Api.Services;

namespace TeacherCorrector.Api.Tests;

/// <summary>Who reaches whose classes, as teachers join a school and leave it. The administrator heads the first school.</summary>
public sealed class MembershipTests : IDisposable
{
    private readonly SchoolApp app = new();

    public void Dispose() => app.Dispose();

    [Fact]
    public async Task TeacherWithoutASchool_IsReachedByNobodyElse()
    {
        using var anne = await app.TeacherAsync("anne@ecole.test", inSchool: false);
        using var head = await app.HeadAsync("rose@ecole.test");
        using var admin = await app.ClientAsync(SchoolApp.AdminEmail);
        var copy = await SendCopyAsync(anne);

        await AssertReachesNothingAsync(admin, copy);
        await AssertReachesNothingAsync(head, copy);
        Assert.Equal(1, await ClassCountAsync(anne));
    }

    [Fact]
    public async Task Joining_OpensTheClassesToTheHead_AndToNobodyElse()
    {
        using var anne = await app.TeacherAsync("anne@ecole.test", inSchool: false);
        using var colleague = await app.TeacherAsync("paul@ecole.test", inSchool: false);
        using var head = await app.HeadAsync("rose@ecole.test");
        using var admin = await app.ClientAsync(SchoolApp.AdminEmail);
        var copy = await SendCopyAsync(anne);

        (await anne.JoinAsync(await head.SchoolCodeAsync())).EnsureSuccessStatusCode();
        (await colleague.JoinAsync(await head.SchoolCodeAsync())).EnsureSuccessStatusCode();

        Assert.Equal(1, await ClassCountAsync(head));
        Assert.Equal(2, (await head.JsonAsync("/api/students")).GetArrayLength());
        Assert.Equal(1, (await head.JsonAsync($"/api/assignments/{copy.Assignment}")).GetProperty("assignment").GetProperty("received").GetInt32());
        Assert.Equal(HttpStatusCode.OK, (await head.GetAsync($"/api/pages/{copy.Page}/image")).StatusCode);
        await AssertReachesNothingAsync(colleague, copy);
        await AssertReachesNothingAsync(admin, copy);
    }

    [Fact]
    public async Task Leaving_ClosesTheClassesAtOnce_AndTheTeacherKeepsThem()
    {
        using var anne = await app.TeacherAsync("anne@ecole.test");
        using var head = await app.ClientAsync(SchoolApp.AdminEmail);
        var copy = await SendCopyAsync(anne);
        Assert.Equal(1, await ClassCountAsync(head));

        (await anne.DeleteAsync("/api/school")).EnsureSuccessStatusCode();

        await AssertReachesNothingAsync(head, copy);
        Assert.Equal(1, await ClassCountAsync(anne));
        Assert.Equal(HttpStatusCode.OK, (await anne.GetAsync($"/api/pages/{copy.Page}/image")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await anne.GetAsync("/api/school")).StatusCode);
    }

    [Fact]
    public async Task Teacher_RemovedByTheHead_LeavesWithTheirClasses()
    {
        using var anne = await app.TeacherAsync("anne@ecole.test");
        using var head = await app.ClientAsync(SchoolApp.AdminEmail);
        var copy = await SendCopyAsync(anne);

        (await head.DeleteAsync($"/api/school/teachers/{await anne.IdAsync()}")).EnsureSuccessStatusCode();

        await AssertReachesNothingAsync(head, copy);
        Assert.Equal(1, await ClassCountAsync(anne));
        Assert.Equal(1, (await head.JsonAsync("/api/school/teachers")).GetArrayLength());
    }

    [Fact]
    public async Task Preview_TellsWhoWillSeeTheClasses_AndAttachesNobody()
    {
        using var anne = await app.TeacherAsync("anne@ecole.test", inSchool: false);
        using var head = await app.HeadAsync("rose@ecole.test");
        await SendCopyAsync(anne);

        var response = await anne.PostAsJsonAsync("/api/school/preview", new { code = await head.SchoolCodeAsync() });

        var preview = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("École des Tilleuls", preview.GetProperty("name").GetString());
        Assert.Equal("Anne Martin", preview.GetProperty("headName").GetString());
        Assert.Equal(HttpStatusCode.NoContent, (await anne.GetAsync("/api/school")).StatusCode);
        Assert.Equal(0, await ClassCountAsync(head));
    }

    [Fact]
    public async Task Code_IsShownToTheHeadOnly()
    {
        using var anne = await app.TeacherAsync("anne@ecole.test");
        using var head = await app.ClientAsync(SchoolApp.AdminEmail);

        var school = await anne.JsonAsync("/api/school");
        Assert.False(school.GetProperty("isHead").GetBoolean());
        Assert.Equal(JsonValueKind.Null, school.GetProperty("code").ValueKind);
        Assert.Equal(SchoolCode.Length, (await head.SchoolCodeAsync()).Length);
    }

    [Theory]
    [InlineData("")]
    [InlineData("-")]
    [InlineData("AAAA-AAAA")]
    public async Task Code_ThatOpensNoSchool_IsRefused(string code)
    {
        using var anne = await app.TeacherAsync("anne@ecole.test", inSchool: false);
        Assert.Equal(HttpStatusCode.BadRequest, (await anne.PostAsJsonAsync("/api/school/preview", new { code })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await anne.JoinAsync(code)).StatusCode);
    }

    [Fact]
    public async Task Code_Renewed_NoLongerOpensTheSchool_AndDetachesNobody()
    {
        using var anne = await app.TeacherAsync("anne@ecole.test");
        using var paul = await app.TeacherAsync("paul@ecole.test", inSchool: false);
        using var head = await app.ClientAsync(SchoolApp.AdminEmail);
        await SendCopyAsync(anne);
        var former = await head.SchoolCodeAsync();

        (await head.PostAsync("/api/school/code", null)).EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.BadRequest, (await paul.JoinAsync(former)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await paul.JoinAsync(await head.SchoolCodeAsync())).StatusCode);
        Assert.Equal(1, await ClassCountAsync(head));
    }

    [Fact]
    public async Task Teacher_InASchool_CannotJoinAnother()
    {
        using var anne = await app.TeacherAsync("anne@ecole.test");
        using var admin = await app.ClientAsync(SchoolApp.AdminEmail);
        using var head = await app.HeadAsync("rose@ecole.test");

        Assert.Equal(HttpStatusCode.Conflict, (await anne.JoinAsync(await head.SchoolCodeAsync())).StatusCode);
        // The same school again, after a double click for example, is no mistake.
        Assert.Equal(HttpStatusCode.NoContent, (await anne.JoinAsync(await admin.SchoolCodeAsync())).StatusCode);
    }

    [Fact]
    public async Task Head_CannotLeaveTheirSchool()
    {
        using var head = await app.HeadAsync("rose@ecole.test");
        using var admin = await app.ClientAsync(SchoolApp.AdminEmail);

        Assert.Equal(HttpStatusCode.Conflict, (await head.DeleteAsync("/api/school")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await head.DeleteAsync($"/api/school/teachers/{await head.IdAsync()}")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await head.JoinAsync(await admin.SchoolCodeAsync())).StatusCode);
    }

    [Fact]
    public async Task Head_OfAnotherSchool_HasNoPowerOverItsTeachers()
    {
        using var anne = await app.TeacherAsync("anne@ecole.test");
        using var head = await app.HeadAsync("rose@ecole.test");
        var copy = await SendCopyAsync(anne);

        await AssertReachesNothingAsync(head, copy);
        Assert.Equal(1, (await head.JsonAsync("/api/school/teachers")).GetArrayLength());
        Assert.Equal(HttpStatusCode.NotFound, (await head.DeleteAsync($"/api/school/teachers/{await anne.IdAsync()}")).StatusCode);
    }

    [Fact]
    public async Task Teacher_HasNoPowerOverTheSchool()
    {
        using var anne = await app.TeacherAsync("anne@ecole.test");
        using var paul = await app.TeacherAsync("paul@ecole.test");

        Assert.Equal(0, (await anne.JsonAsync("/api/school/teachers")).GetArrayLength());
        Assert.Equal(HttpStatusCode.NotFound, (await anne.PostAsync("/api/school/code", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await anne.DeleteAsync($"/api/school/teachers/{await paul.IdAsync()}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await paul.GetAsync("/api/school")).StatusCode);
    }

    [Fact]
    public async Task Head_GivesAClassToATeacherOfTheSchool_AndToNobodyElse()
    {
        using var anne = await app.TeacherAsync("anne@ecole.test");
        using var stranger = await app.TeacherAsync("paul@ecole.test", inSchool: false);
        using var head = await app.ClientAsync(SchoolApp.AdminEmail);

        var classroom = await head.CreateAsync("/api/classrooms", new { name = "CP", level = "CP", teacherId = await anne.IdAsync() });
        Assert.Equal(1, await ClassCountAsync(anne));

        var refused = await head.PutAsJsonAsync($"/api/classrooms/{classroom}", new { name = "CP", level = "CP", teacherId = await stranger.IdAsync() });
        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        Assert.Equal(0, await ClassCountAsync(stranger));

        // Without a choice, the class stays with its teacher.
        (await head.PutAsJsonAsync($"/api/classrooms/{classroom}", new { name = "CP A", level = "CP" })).EnsureSuccessStatusCode();
        Assert.Equal("CP A", (await anne.JsonAsync("/api/classrooms"))[0].GetProperty("name").GetString());
    }

    private static async Task<int> ClassCountAsync(HttpClient client) => (await client.JsonAsync("/api/classrooms")).GetArrayLength();

    private static async Task<SentCopy> SendCopyAsync(HttpClient teacher)
    {
        var (classroom, assignment, students) = await teacher.ClassAsync();
        (await teacher.SendPageAsync(assignment, students[0], SchoolRequests.Jpeg)).EnsureSuccessStatusCode();
        var copy = (await teacher.JsonAsync($"/api/assignments/{assignment}")).GetProperty("copies")[0];
        return new(classroom, assignment, students[0], copy.GetProperty("copyId").GetInt32(), copy.GetProperty("pageIds")[0].GetInt32());
    }

    /// <summary>Tries every request on a class and what it contains. Each one is valid: only the access rule can refuse it.</summary>
    private static async Task AssertReachesNothingAsync(HttpClient client, SentCopy copy)
    {
        foreach (var list in new[] { "classrooms", "students", "assignments", $"students?classroomId={copy.Classroom}" })
            Assert.Equal((list, 0), (list, (await client.JsonAsync($"/api/{list}")).GetArrayLength()));

        object classroom = new { name = "CP", level = "CP" }, person = new { firstName = "Léo", lastName = "Durand" };
        object assignment = new { title = "Dictée", kind = "Dictation", givenOn = "2026-12-01", referenceText = "Le chat dort.", maxScore = 20, classroomId = copy.Classroom };
        var studentCopy = $"assignments/{copy.Assignment}/students/{copy.Student}";
        (string Method, string Path, object? Body)[] requests =
        [
            ("PUT", $"classrooms/{copy.Classroom}", classroom),
            ("POST", $"classrooms/{copy.Classroom}/students", new[] { person }),
            ("DELETE", $"classrooms/{copy.Classroom}", null),
            ("PUT", $"students/{copy.Student}", person),
            ("DELETE", $"students/{copy.Student}", null),
            ("GET", $"assignments/{copy.Assignment}", null),
            ("POST", "assignments", assignment),
            ("PUT", $"assignments/{copy.Assignment}", assignment),
            ("POST", $"assignments/{copy.Assignment}/reference-text", null),
            ("DELETE", $"assignments/{copy.Assignment}", null),
            ("PUT", $"copies/{copy.Id}/student", new { studentId = copy.Student }),
            ("GET", $"pages/{copy.Page}/image", null),
            ("GET", $"pages/{copy.Page}/reading", null),
            ("PUT", $"pages/{copy.Page}/reading", new { isChecked = true, lines = new[] { new[] { new { text = "Le" } } } }),
            ("DELETE", $"pages/{copy.Page}", null),
            ("POST", $"{studentCopy}/reading", null),
            ("POST", $"{studentCopy}/grading", null),
            ("POST", $"{studentCopy}/grading/categories", null),
            ("PUT", $"{studentCopy}/grading", new { length = 1, hasCareBonus = false, mistakes = Array.Empty<object>() }),
            ("PUT", $"{studentCopy}/grading/approval", null),
            ("DELETE", $"{studentCopy}/grading/approval", null)
        ];
        foreach (var (method, path, body) in requests)
        {
            using var request = new HttpRequestMessage(new HttpMethod(method), $"/api/{path}") { Content = body is null ? null : JsonContent.Create(body) };
            Assert.Equal((method, path, HttpStatusCode.NotFound), (method, path, (await client.SendAsync(request)).StatusCode));
        }

        foreach (var path in new[] { $"{studentCopy}/pages", $"assignments/{copy.Assignment}/pages" })
            Assert.Equal((path, HttpStatusCode.NotFound), (path, (await client.SendPhotoAsync($"/api/{path}")).StatusCode));
    }

    private sealed record SentCopy(int Classroom, int Assignment, int Student, int Id, int Page);
}
