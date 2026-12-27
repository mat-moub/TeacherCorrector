using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TeacherCorrector.Api.Data;
using TeacherCorrector.Api.Demo;

namespace TeacherCorrector.Api.Tests;

public sealed class DemoTests
{
    /// <summary>The routes a visitor needs to grade a dictation. Anything else must stay closed: this list is changed on purpose only.</summary>
    private static readonly string[] OpenRoutes =
    [
        "DELETE api/assignments/{assignmentId:int}/students/{studentId:int}/grading",
        "DELETE api/assignments/{assignmentId:int}/students/{studentId:int}/grading/approval",
        "DELETE api/copies/{id:int}",
        "DELETE api/copies/{id:int}/reading",
        "DELETE api/pages/{id:int}",
        "GET api/assignments/{id:int}",
        "GET api/pages/{id:int}/image",
        "GET api/pages/{id:int}/reading",
        "POST api/assignments/{assignmentId:int}/reference-text",
        "POST api/assignments/{assignmentId:int}/students/{studentId:int}/grading",
        "POST api/assignments/{assignmentId:int}/students/{studentId:int}/grading/categories",
        "POST api/assignments/{assignmentId:int}/students/{studentId:int}/pages",
        "POST api/assignments/{assignmentId:int}/students/{studentId:int}/reading",
        "POST api/reference-text/frames",
        "POST api/reference-text/photo",
        "PUT api/assignments/{assignmentId:int}/students/{studentId:int}/grading",
        "PUT api/assignments/{assignmentId:int}/students/{studentId:int}/grading/approval",
        "PUT api/assignments/{assignmentId:int}/students/{studentId:int}/grading/words/{position:int}",
        "PUT api/assignments/{id:int}",
        "PUT api/pages/{id:int}/image",
        "PUT api/pages/{id:int}/reading"
    ];

    [Fact]
    public async Task Trial_FromTheTextToTheScore_NeedsNoAccount()
    {
        using var app = new SchoolApp();
        app.MainReader.Lines = app.SecondReader.Lines = ["Le cha dort."];
        using var visitor = await VisitorAsync(app);
        var (assignment, students) = await PrepareAsync(visitor);

        (await visitor.SendPageAsync(assignment, students[0], SchoolRequests.Jpeg)).EnsureSuccessStatusCode();
        Assert.True(await app.ReadNextAsync());
        var page = (await visitor.JsonAsync($"/api/assignments/{assignment}")).GetProperty("copies")[0].GetProperty("pageIds")[0].GetInt32();
        var lines = (await visitor.JsonAsync($"/api/pages/{page}/reading")).GetProperty("lines");
        (await visitor.PutAsJsonAsync($"/api/pages/{page}/reading", new { isChecked = true, lines })).EnsureSuccessStatusCode();
        var grading = $"/api/assignments/{assignment}/students/{students[0]}/grading";
        (await visitor.PostAsync(grading, null)).EnsureSuccessStatusCode();
        (await visitor.PostAsync($"{grading}/categories", null)).EnsureSuccessStatusCode();
        var approved = await (await visitor.PutAsync($"{grading}/approval", null)).Content.ReadFromJsonAsync<JsonElement>();

        Assert.True(approved.GetProperty("isApproved").GetBoolean());
        Assert.Equal(1, approved.GetProperty("countedMistakes").GetInt32());
        Assert.True((await visitor.JsonAsync("/api/session")).GetProperty("isDemo").GetBoolean());
    }

    [Theory]
    [InlineData(false, "test-key")]
    [InlineData(true, "")]
    public async Task Trial_WhileClosedOrWithoutReading_IsNeitherOfferedNorOpened(bool isOpen, string readingKey)
    {
        using var app = new SchoolApp { IsDemoOpen = isOpen, ReadingKey = readingKey };
        using var client = await app.ClientAsync();

        Assert.False((await client.JsonAsync("/api/account/options")).GetProperty("canTryDemo").GetBoolean());
        Assert.Equal(HttpStatusCode.Forbidden, (await StartAsync(client)).StatusCode);
    }

    [Fact]
    public async Task Trial_WithoutASession_OrWithATeacherAccount_CannotBeReadNorErased()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        using var nobody = await app.ClientAsync();

        Assert.Equal(HttpStatusCode.Unauthorized, (await nobody.GetAsync("/api/demo")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await nobody.DeleteAsync("/api/demo")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await anne.GetAsync("/api/demo")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await anne.DeleteAsync("/api/demo")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await StartAsync(anne)).StatusCode);
    }

    [Fact]
    public async Task Trial_ReachesOnlyTheRoutesOpenedToIt()
    {
        using var app = new SchoolApp();
        using var visitor = await VisitorAsync(app);
        var routes = app.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .Where(e => e.Metadata.GetMetadata<IAuthorizeData>() is { Roles: null })
            .SelectMany(e => e.Metadata.GetMetadata<HttpMethodMetadata>()!.HttpMethods.Select(m => (Name: $"{m} {e.RoutePattern.RawText}", Method: m, e.RoutePattern.RawText, IsOpen: e.Metadata.GetMetadata<OpenToDemoAttribute>() is not null)))
            .ToList();

        Assert.Equal(OpenRoutes, routes.Where(r => r.IsOpen).Select(r => r.Name).Order(StringComparer.Ordinal));
        foreach (var route in routes.Where(r => !r.IsOpen))
        {
            var path = route.RawText!.Replace(":int}", "}", StringComparison.Ordinal);
            path = Regex.Replace(path, "{[^}]+}", "1");
            // A form, without which the routes that receive a photo are not even chosen.
            using var form = new MultipartFormDataContent();
            using var request = new HttpRequestMessage(new(route.Method), $"/{path}") { Content = route.Method == "POST" ? form : null };
            Assert.True((await visitor.SendAsync(request)).StatusCode == HttpStatusCode.Forbidden, route.Name);
        }

        Assert.Equal(HttpStatusCode.Forbidden, (await visitor.GetAsync("/api/teachers")).StatusCode);
    }

    [Fact]
    public async Task Trial_OfAnotherVisitor_IsNotFound()
    {
        using var app = new SchoolApp();
        using var first = await VisitorAsync(app);
        using var second = await VisitorAsync(app);
        var (assignment, students) = await PrepareAsync(first);
        (await first.SendPageAsync(assignment, students[0], SchoolRequests.Jpeg)).EnsureSuccessStatusCode();
        var page = (await first.JsonAsync($"/api/assignments/{assignment}")).GetProperty("copies")[0].GetProperty("pageIds")[0].GetInt32();

        Assert.Equal(HttpStatusCode.NotFound, (await second.GetAsync($"/api/assignments/{assignment}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await second.GetAsync($"/api/pages/{page}/image")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await second.SendPageAsync(assignment, students[1], SchoolRequests.Jpeg)).StatusCode);
    }

    [Fact]
    public async Task Photos_AfterTheThird_AreRefused()
    {
        using var app = new SchoolApp();
        using var visitor = await VisitorAsync(app);
        var (assignment, students) = await PrepareAsync(visitor);
        Assert.Equal(3, students.Length);

        // Refused before it counts: it is not a photo.
        Assert.Equal(HttpStatusCode.BadRequest, (await visitor.SendPageAsync(assignment, students[0], [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12])).StatusCode);
        foreach (var student in students)
        {
            (await visitor.SendPageAsync(assignment, student, SchoolRequests.Jpeg)).EnsureSuccessStatusCode();
        }

        Assert.Equal(0, (await visitor.JsonAsync("/api/demo")).GetProperty("photosLeft").GetInt32());
        Assert.Equal(HttpStatusCode.Conflict, (await visitor.SendPageAsync(assignment, students[0], SchoolRequests.Jpeg)).StatusCode);
        Assert.Equal(3, Directory.GetFiles(app.StoragePath).Length);
    }

    [Fact]
    public async Task Trial_FromTheSameDevice_WaitsHalfAnHour_EvenOnceErased()
    {
        using var app = new SchoolApp();
        using var visitor = await VisitorAsync(app);
        (await visitor.DeleteAsync("/api/demo")).EnsureSuccessStatusCode();

        app.Clock.Advance(TimeSpan.FromMinutes(20));
        var refused = await StartAsync(visitor);
        Assert.Equal(HttpStatusCode.TooManyRequests, refused.StatusCode);
        Assert.Contains("Réessayez dans 10 minutes.", (await refused.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("detail").GetString(), StringComparison.Ordinal);

        app.Clock.Advance(TimeSpan.FromMinutes(11));
        (await StartAsync(visitor)).EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task Trials_FromTheSameNetwork_AreLimitedToFive()
    {
        using var app = new SchoolApp();
        for (var i = 0; i < 5; i++)
        {
            (await VisitorAsync(app)).Dispose();
        }

        using var sixth = await app.ClientAsync();

        Assert.Equal(HttpStatusCode.TooManyRequests, (await StartAsync(sixth)).StatusCode);
        app.Clock.Advance(TimeSpan.FromMinutes(31));
        (await StartAsync(sixth)).EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task Trial_WhenTooManyAreOpen_Waits()
    {
        using var app = new SchoolApp { MaxOpenTrials = 1 };
        using var first = await VisitorAsync(app);
        using var second = await app.ClientAsync();

        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await StartAsync(second)).StatusCode);
        (await first.DeleteAsync("/api/demo")).EnsureSuccessStatusCode();
        (await StartAsync(second)).EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task Trial_OnceOver_IsErasedWithItsPhotos_AndNothingElse()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var (_, real, pupils) = await anne.ClassAsync();
        (await anne.SendPageAsync(real, pupils[0], SchoolRequests.Jpeg)).EnsureSuccessStatusCode();
        using var visitor = await VisitorAsync(app);
        var (assignment, students) = await PrepareAsync(visitor);
        (await visitor.SendPageAsync(assignment, students[0], SchoolRequests.Jpeg)).EnsureSuccessStatusCode();

        await app.CleanDemoAsync();
        Assert.Equal(2, Directory.GetFiles(app.StoragePath).Length);
        app.Clock.Advance(TimeSpan.FromHours(2));
        await app.CleanDemoAsync();

        Assert.Single(Directory.GetFiles(app.StoragePath));
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal(0, await db.DemoTrials.CountAsync());
        Assert.Equal(1, await db.Classrooms.CountAsync());
        Assert.False(await db.Users.AnyAsync(u => u.Email!.EndsWith("demo.invalid")));
    }

    [Fact]
    public async Task Trial_ErasedByTheVisitor_LeavesNoPhotoNorSession()
    {
        using var app = new SchoolApp();
        using var visitor = await VisitorAsync(app);
        var (assignment, students) = await PrepareAsync(visitor);
        (await visitor.SendPageAsync(assignment, students[0], SchoolRequests.Jpeg)).EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.NoContent, (await visitor.DeleteAsync("/api/demo")).StatusCode);

        Assert.Empty(Directory.GetFiles(app.StoragePath));
        Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.GetAsync($"/api/assignments/{assignment}")).StatusCode);
    }

    [Fact]
    public async Task Budget_OfTheTrials_IsApartFromTheTeachers()
    {
        // Worth two credits: the first page read uses them up.
        using var app = new SchoolApp { CommonDemoBudget = 0.01m };
        app.MainReader.Lines = app.SecondReader.Lines = ["Le chat dort."];
        using var alone = await app.TeacherAsync("seule@ecole.test", inSchool: false);
        using var visitor = await VisitorAsync(app);
        var (assignment, students) = await PrepareAsync(visitor);
        foreach (var student in students.Take(2))
        {
            (await visitor.SendPageAsync(assignment, student, SchoolRequests.Jpeg)).EnsureSuccessStatusCode();
        }

        Assert.True(await app.ReadNextAsync());
        Assert.False(await app.ReadNextAsync());

        Assert.True((await visitor.JsonAsync($"/api/assignments/{assignment}")).GetProperty("isReadingPaused").GetBoolean());
        Assert.Equal(200, (await alone.JsonAsync("/api/credits")).GetProperty("remaining").GetInt32());
        using var next = await app.ClientAsync();
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await StartAsync(next)).StatusCode);
    }

    [Fact]
    public async Task Budget_OfTheTeachersWithoutASchool_OnceSpent_LeavesTheTrialsAlone()
    {
        using var app = new SchoolApp { CommonBudget = 0 };
        app.MainReader.Lines = app.SecondReader.Lines = ["Le chat dort."];
        using var visitor = await VisitorAsync(app);
        var (assignment, students) = await PrepareAsync(visitor);
        (await visitor.SendPageAsync(assignment, students[0], SchoolRequests.Jpeg)).EnsureSuccessStatusCode();

        Assert.True(await app.ReadNextAsync());
    }

    [Fact]
    public async Task Budget_OfOneTrial_StopsTheAiCalls()
    {
        using var app = new SchoolApp();
        app.SecondReader.Lines = ["Le chat dort."];
        using var visitor = await VisitorAsync(app);

        // Ten credits, and a text read on a photo is worth a little less than one.
        var answers = new List<HttpStatusCode>();
        for (var i = 0; i < 13; i++) answers.Add((await visitor.SendPhotoAsync("/api/reference-text/photo")).StatusCode);

        Assert.Equal(HttpStatusCode.OK, answers[0]);
        Assert.Equal(HttpStatusCode.Conflict, answers[^1]);
    }

    [Fact]
    public async Task Budget_OfATrialErasedDuringACall_IsStillTheOneCharged()
    {
        using var app = new SchoolApp();
        app.MainReader.Lines = app.SecondReader.Lines = ["Le chat dort."];
        using var visitor = await VisitorAsync(app);
        var (assignment, students) = await PrepareAsync(visitor);
        (await visitor.SendPageAsync(assignment, students[0], SchoolRequests.Jpeg)).EnsureSuccessStatusCode();
        app.SecondReader.Meanwhile = async () => (await visitor.DeleteAsync("/api/demo")).EnsureSuccessStatusCode();

        Assert.True(await app.ReadNextAsync());

        await using var scope = app.Services.CreateAsyncScope();
        var charge = await scope.ServiceProvider.GetRequiredService<AppDbContext>().AiCharges.SingleAsync();
        Assert.True(charge is { TeacherId: null, IsFromDemoBudget: true, IsFromCommonBudget: false });
    }

    [Fact]
    public async Task Accounts_OfTheTrials_AreNotListedToTheAdministrator()
    {
        using var app = new SchoolApp();
        using var visitor = await VisitorAsync(app);
        using var admin = await app.ClientAsync(SchoolApp.AdminEmail);

        Assert.Equal(1, (await admin.JsonAsync("/api/teachers")).GetArrayLength());
    }

    /// <summary>Someone on a new device, a trial open.</summary>
    private static async Task<HttpClient> VisitorAsync(SchoolApp app)
    {
        var client = await app.ClientAsync();
        (await StartAsync(client)).EnsureSuccessStatusCode();
        return client;
    }

    private static Task<HttpResponseMessage> StartAsync(HttpClient client) => client.PostAsync("/api/demo", null);

    /// <summary>Gives the dictated text of a trial.</summary>
    private static async Task<(int AssignmentId, int[] StudentIds)> PrepareAsync(HttpClient visitor)
    {
        var id = (await visitor.JsonAsync("/api/demo")).GetProperty("assignmentId").GetInt32();
        (await visitor.PutAsJsonAsync($"/api/assignments/{id}",
            new { title = "Dictée d’essai", kind = "Dictation", givenOn = "2026-12-01", referenceText = "Le chat dort.", maxScore = 20, classroomId = 0 })).EnsureSuccessStatusCode();
        var copies = (await visitor.JsonAsync($"/api/assignments/{id}")).GetProperty("copies");
        return (id, [.. copies.EnumerateArray().Select(c => c.GetProperty("studentId").GetInt32())]);
    }
}
