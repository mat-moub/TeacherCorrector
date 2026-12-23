using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using TeacherCorrector.Api.Credits;

namespace TeacherCorrector.Api.Tests;

public sealed class CreditTests
{
    /// <summary>A budget of one credit: a single page or question uses it up.</summary>
    private const decimal OneCredit = 0.005m;

    [Fact]
    public async Task Credits_OfANewTeacher_AreTheWeeklyAllowance()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        Assert.Equal((1000, 1000), await CreditsAsync(anne));
    }

    [Fact]
    public async Task Credits_WithoutASession_AreRefused()
    {
        using var app = new SchoolApp();
        using var visitor = await app.ClientAsync();
        Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.GetAsync("/api/credits")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await GrantAsync(visitor, "someone", 10)).StatusCode);
    }

    [Fact]
    public async Task Credits_CannotBeGrantedByATeacher()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        using var paul = await app.TeacherAsync("paul@ecole.test");
        Assert.Equal(HttpStatusCode.Forbidden, (await GrantAsync(paul, await IdAsync(anne), 10)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await GrantAsync(anne, await IdAsync(anne), 10)).StatusCode);
        Assert.Equal((1000, 1000), await CreditsAsync(anne));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(10001)]
    public async Task Grant_OfAnUnreasonableAmount_IsRefused(int credits)
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        using var admin = await app.ClientAsync(SchoolApp.AdminEmail);
        Assert.Equal(HttpStatusCode.BadRequest, (await GrantAsync(admin, await IdAsync(anne), credits)).StatusCode);
    }

    [Fact]
    public async Task Grant_ToAnUnknownAccount_IsNotFound()
    {
        using var app = new SchoolApp();
        using var admin = await app.ClientAsync(SchoolApp.AdminEmail);
        Assert.Equal(HttpStatusCode.NotFound, (await GrantAsync(admin, "nobody", 10)).StatusCode);
    }

    [Fact]
    public async Task Grant_AddsToTheCurrentWeekOnly()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        using var admin = await app.ClientAsync(SchoolApp.AdminEmail);
        (await GrantAsync(admin, await IdAsync(anne), 200)).EnsureSuccessStatusCode();
        Assert.Equal((1200, 1200), await CreditsAsync(anne));
        var listed = (await admin.JsonAsync("/api/teachers")).EnumerateArray().Single(t => t.GetProperty("email").GetString() == "anne@ecole.test");
        Assert.Equal(1200, listed.GetProperty("credits").GetProperty("remaining").GetInt32());

        app.Clock.Advance(TimeSpan.FromDays(7));
        using var later = await app.ClientAsync("anne@ecole.test");
        Assert.Equal((1000, 1000), await CreditsAsync(later));
    }

    [Fact]
    public async Task Week_TurnsOnMondayAtMidnightInFrance()
    {
        using var app = new SchoolApp();
        app.Clock.MoveTo(new(2026, 12, 27, 22, 30, 0, TimeSpan.Zero));
        Assert.Equal(new DateOnly(2026, 12, 28), await RenewalAsync(app));
        app.Clock.MoveTo(new(2026, 12, 27, 23, 30, 0, TimeSpan.Zero));
        Assert.Equal(new DateOnly(2027, 1, 4), await RenewalAsync(app));
    }

    [Fact]
    public async Task PageReading_IsChargedToTheTeacherOfTheClass()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        using var admin = await app.ClientAsync(SchoolApp.AdminEmail);
        var (_, assignment, students) = await anne.ClassAsync();
        // Sent by the administrator, for the class of Anne.
        (await admin.SendPageAsync(assignment, students[0], SchoolRequests.Jpeg)).EnsureSuccessStatusCode();

        await app.ReadNextAsync();

        // 0.0055 euro: a credit started counts as used.
        Assert.Equal((998, 1000), await CreditsAsync(anne));
        Assert.Equal((1000, 1000), await CreditsAsync(admin));
    }

    [Fact]
    public async Task PageReading_ThatFails_ChargesWhatWasBilled()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        await SendPageAsync(anne);
        app.SecondReader.Failure = new HttpRequestException("over the quota");

        await app.ReadNextAsync();

        Assert.Equal((999, 1000), await CreditsAsync(anne));
    }

    [Fact]
    public async Task Page_OfATeacherWithoutCredit_Waits_WithoutStoppingTheOthers()
    {
        using var app = new SchoolApp { WeeklyBudget = OneCredit };
        using var anne = await app.TeacherAsync("anne@ecole.test");
        using var paul = await app.TeacherAsync("paul@ecole.test");
        var (assignment, students) = await SendPageAsync(anne);
        Assert.True(await app.ReadNextAsync());
        (await anne.SendPageAsync(assignment, students[1], SchoolRequests.Jpeg)).EnsureSuccessStatusCode();
        var other = await SendPageAsync(paul);

        Assert.True(await app.ReadNextAsync());
        Assert.False(await app.ReadNextAsync());

        Assert.Equal("Done", await ReadingAsync(paul, other.Assignment, other.Students[0]));
        Assert.Equal("Pending", await ReadingAsync(anne, assignment, students[1]));
        Assert.True(await IsPausedAsync(anne, assignment));

        using var admin = await app.ClientAsync(SchoolApp.AdminEmail);
        (await GrantAsync(admin, await IdAsync(anne), 10)).EnsureSuccessStatusCode();

        Assert.False(await IsPausedAsync(anne, assignment));
        Assert.True(await app.ReadNextAsync());
        Assert.Equal("Done", await ReadingAsync(anne, assignment, students[1]));
    }

    [Fact]
    public async Task Page_OfATeacherWithoutCredit_IsReadTheNextWeek()
    {
        using var app = new SchoolApp { WeeklyBudget = OneCredit };
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var (assignment, students) = await SendPageAsync(anne);
        await app.ReadNextAsync();
        (await anne.SendPageAsync(assignment, students[1], SchoolRequests.Jpeg)).EnsureSuccessStatusCode();
        Assert.False(await app.ReadNextAsync());

        app.Clock.Advance(TimeSpan.FromDays(7));

        Assert.True(await app.ReadNextAsync());
    }

    [Fact]
    public async Task DictatedText_WithoutCredit_IsNotAskedFor()
    {
        using var app = new SchoolApp { WeeklyBudget = OneCredit };
        app.MainReader.Lines = app.SecondReader.Lines = ["Le chat dort"];
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var (assignment, _) = await SendPageAsync(anne);
        await app.ReadNextAsync();
        var reads = app.SecondReader.Calls;

        var deduced = await anne.PostAsync($"/api/assignments/{assignment}/reference-text", null);
        var photographed = await anne.SendPhotoAsync("/api/reference-text/photo");

        Assert.Equal(HttpStatusCode.Conflict, deduced.StatusCode);
        Assert.Contains("crédits", (await deduced.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("detail").GetString(), StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.Conflict, photographed.StatusCode);
        Assert.Empty(app.Deducer.Copies);
        Assert.Equal(reads, app.SecondReader.Calls);
    }

    [Fact]
    public async Task DictatedText_Deduced_IsChargedToTheTeacherOfTheClass()
    {
        using var app = new SchoolApp();
        app.MainReader.Lines = app.SecondReader.Lines = ["Le chat dort"];
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var (assignment, _) = await SendPageAsync(anne);
        await app.ReadNextAsync();
        using var admin = await app.ClientAsync(SchoolApp.AdminEmail);

        (await admin.PostAsync($"/api/assignments/{assignment}/reference-text", null)).EnsureSuccessStatusCode();

        // The page, then a question worth one credit.
        Assert.Equal((997, 1000), await CreditsAsync(anne));
        Assert.Equal((1000, 1000), await CreditsAsync(admin));
    }

    [Fact]
    public async Task Categories_WithoutCredit_AreRefused_ButTheCopyIsStillGraded()
    {
        using var app = new SchoolApp { WeeklyBudget = OneCredit };
        app.MainReader.Lines = app.SecondReader.Lines = ["Le cha dort."];
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var (assignment, students) = await SendPageAsync(anne);
        await app.ReadNextAsync();
        var page = (await anne.JsonAsync($"/api/assignments/{assignment}")).GetProperty("copies").EnumerateArray()
            .Single(c => c.GetProperty("studentId").GetInt32() == students[0]).GetProperty("pageIds")[0].GetInt32();
        var reading = await anne.JsonAsync($"/api/pages/{page}/reading");
        (await anne.PutAsJsonAsync($"/api/pages/{page}/reading", new { isChecked = true, lines = reading.GetProperty("lines") })).EnsureSuccessStatusCode();
        var grading = $"/api/assignments/{assignment}/students/{students[0]}/grading";

        (await anne.PostAsync(grading, null)).EnsureSuccessStatusCode();
        var refused = await anne.PostAsync($"{grading}/categories", null);

        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
    }

    [Fact]
    public async Task Teacher_WhoUsedCredits_CanStillBeDeleted()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var id = await IdAsync(anne);
        using var admin = await app.ClientAsync(SchoolApp.AdminEmail);
        (await GrantAsync(admin, id, 10)).EnsureSuccessStatusCode();
        (await anne.SendPhotoAsync("/api/reference-text/photo")).Dispose();

        (await admin.DeleteAsync($"/api/teachers/{id}")).EnsureSuccessStatusCode();
    }

    private static async Task<(int Assignment, int[] Students)> SendPageAsync(HttpClient teacher)
    {
        var (_, assignment, students) = await teacher.ClassAsync();
        (await teacher.SendPageAsync(assignment, students[0], SchoolRequests.Jpeg)).EnsureSuccessStatusCode();
        return (assignment, students);
    }

    private static async Task<string> IdAsync(HttpClient client) => (await client.JsonAsync("/api/session")).GetProperty("id").GetString()!;

    private static async Task<(int Remaining, int Total)> CreditsAsync(HttpClient client)
    {
        var credits = await client.JsonAsync("/api/credits");
        return (credits.GetProperty("remaining").GetInt32(), credits.GetProperty("total").GetInt32());
    }

    private static async Task<DateOnly> RenewalAsync(SchoolApp app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        return (await scope.ServiceProvider.GetRequiredService<CreditService>().BalanceAsync("anyone", CancellationToken.None)).RenewsOn;
    }

    private static Task<HttpResponseMessage> GrantAsync(HttpClient client, string teacherId, int credits) =>
        client.PostAsJsonAsync($"/api/teachers/{teacherId}/credits", new { credits });

    private static async Task<bool> IsPausedAsync(HttpClient client, int assignment) =>
        (await client.JsonAsync($"/api/assignments/{assignment}")).GetProperty("isReadingPaused").GetBoolean();

    private static async Task<string?> ReadingAsync(HttpClient client, int assignment, int student) =>
        (await client.JsonAsync($"/api/assignments/{assignment}")).GetProperty("copies").EnumerateArray()
            .Single(c => c.GetProperty("studentId").GetInt32() == student).GetProperty("reading").GetString();
}
