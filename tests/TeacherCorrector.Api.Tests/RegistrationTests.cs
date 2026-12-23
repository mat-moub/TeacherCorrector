using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TeacherCorrector.Api.Auth;
using TeacherCorrector.Api.Data;

namespace TeacherCorrector.Api.Tests;

public sealed class RegistrationTests : IDisposable
{
    private const string Email = "anne@ecole.test";
    private const string OtherPassword = "un-autre-mot-de-passe";
    private readonly SchoolApp app = new();

    public void Dispose() => app.Dispose();

    [Fact]
    public async Task SignUp_ThenConfirmation_OpensAnEmptyAccountWithoutASchool()
    {
        using var client = await app.ClientAsync();
        Assert.Equal(HttpStatusCode.Accepted, (await SignUpAsync(client)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.GetAsync("/api/session")).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await ConfirmAsync(client)).StatusCode);
        var session = await client.JsonAsync("/api/session");
        Assert.Equal("Anne", session.GetProperty("firstName").GetString());
        Assert.False(session.GetProperty("isAdministrator").GetBoolean());
        Assert.False(session.GetProperty("isHead").GetBoolean());
        Assert.Equal(HttpStatusCode.NoContent, (await client.GetAsync("/api/school")).StatusCode);
        Assert.Equal(0, (await client.JsonAsync("/api/classrooms")).GetArrayLength());
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/teachers")).StatusCode);
    }

    [Fact]
    public async Task SignUp_LinkPointsToTheSiteOfTheSettings()
    {
        using var client = await app.ClientAsync();
        client.DefaultRequestHeaders.Host = "piege.test";
        await SignUpAsync(client);
        var message = Assert.Single(app.Mailbox.Messages);
        Assert.Contains("https://site.test/confirmer#compte=", message.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("piege.test", message.Html, StringComparison.Ordinal);
        Assert.DoesNotContain("Anne", message.Html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SignUp_WithAKnownAddress_AnswersTheSameAndOnlyTellsItsOwner()
    {
        using var anne = await app.TeacherAsync(Email);
        using var client = await app.ClientAsync();
        var known = await SignUpAsync(client, password: OtherPassword);
        var unknown = await SignUpAsync(client, "paul@ecole.test");
        Assert.Equal(unknown.StatusCode, known.StatusCode);
        Assert.Equal(await unknown.Content.ReadAsStringAsync(), await known.Content.ReadAsStringAsync());
        Assert.Equal("Vous avez déjà un compte", app.Mailbox.Messages.Single(m => m.To == Email).Subject);
        // The password in place is still the only one.
        Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAsync(client, OtherPassword)).StatusCode);
    }

    [Fact]
    public async Task SignUp_Twice_KeepsTheLastPasswordAndBreaksTheFirstLink()
    {
        using var client = await app.ClientAsync();
        await SignUpAsync(client);
        var first = app.Mailbox.LastLink(Email);
        await SignUpAsync(client, password: OtherPassword);
        Assert.Equal(HttpStatusCode.BadRequest, (await OpenLinkAsync(client, first, SchoolApp.Password)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await ConfirmAsync(client, OtherPassword)).StatusCode);
    }

    [Fact]
    public async Task Confirmation_WithoutThePasswordOfTheSignUp_IsRefused()
    {
        // Someone signed up with the address of another person, who opens the link.
        using var client = await app.ClientAsync();
        await SignUpAsync(client);
        Assert.Equal(HttpStatusCode.BadRequest, (await ConfirmAsync(client, OtherPassword)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await LoginAsync(client)).StatusCode);
    }

    [Fact]
    public async Task Confirmation_WithAWrongLink_IsRefused()
    {
        using var client = await app.ClientAsync();
        await SignUpAsync(client);
        var (id, token) = app.Mailbox.LastLink(Email);
        Assert.Equal(HttpStatusCode.BadRequest, (await OpenLinkAsync(client, (id, "faux"), SchoolApp.Password)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await OpenLinkAsync(client, ("inconnu", token), SchoolApp.Password)).StatusCode);
    }

    [Fact]
    public async Task Login_BeforeTheConfirmation_SendsAnotherLinkToWhoKnowsThePassword()
    {
        using var client = await app.ClientAsync();
        await SignUpAsync(client);
        Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAsync(client, OtherPassword)).StatusCode);
        Assert.Single(app.Mailbox.Messages);
        Assert.Equal(HttpStatusCode.Forbidden, (await LoginAsync(client)).StatusCode);
        Assert.Equal(2, app.Mailbox.Messages.Count);
        Assert.Equal(HttpStatusCode.NoContent, (await ConfirmAsync(client)).StatusCode);
    }

    [Theory]
    [InlineData("Anne", Email, "court")]
    [InlineData("Anne", "pas-une-adresse", SchoolApp.Password)]
    [InlineData("", Email, SchoolApp.Password)]
    public async Task SignUp_WithWrongFields_IsRefused(string firstName, string email, string password)
    {
        using var client = await app.ClientAsync();
        var response = await client.PostAsJsonAsync("/api/account", new { firstName, lastName = "Martin", email, password });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(app.Mailbox.Messages);
    }

    [Theory]
    [InlineData(false, "mail-key")]
    [InlineData(true, "")]
    public async Task SignUp_WhileClosedOrWithoutMail_IsRefused(bool isOpen, string mailKey)
    {
        using var closed = new SchoolApp { IsRegistrationOpen = isOpen, MailKey = mailKey };
        using var client = await closed.ClientAsync();
        Assert.False((await client.JsonAsync("/api/account/options")).GetProperty("canSignUp").GetBoolean());
        Assert.Equal(HttpStatusCode.Forbidden, (await SignUpAsync(client)).StatusCode);
    }

    [Fact]
    public async Task SignUp_WhenTheMessageCannotLeave_CanBeDoneAgain()
    {
        using var client = await app.ClientAsync();
        app.Mailbox.IsDown = true;
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await SignUpAsync(client)).StatusCode);
        app.Mailbox.IsDown = false;
        Assert.Equal(HttpStatusCode.Accepted, (await SignUpAsync(client)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await ConfirmAsync(client)).StatusCode);
    }

    [Fact]
    public async Task SignUp_ForgetsTheAddressesNobodyConfirmed()
    {
        using var client = await app.ClientAsync();
        await SignUpAsync(client);
        app.Clock.Advance(TimeSpan.FromDays(8));
        using var paul = await app.TeacherAsync("paul@ecole.test");
        await SignUpAsync(client, "lea@ecole.test");
        await using var scope = app.Services.CreateAsyncScope();
        var addresses = await scope.ServiceProvider.GetRequiredService<AppDbContext>().Users.Select(u => u.Email).OrderBy(e => e).ToListAsync();
        Assert.Equal([SchoolApp.AdminEmail, "lea@ecole.test", "paul@ecole.test"], addresses);
    }

    [Fact]
    public async Task Messages_ToOneAddress_AreLimited()
    {
        using var client = await app.ClientAsync();
        for (var i = 0; i < MailboxProtection.MessagesPerHour; i++) Assert.Equal(HttpStatusCode.Accepted, (await SignUpAsync(client)).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await SignUpAsync(client)).StatusCode);
        Assert.Equal(HttpStatusCode.Accepted, (await SignUpAsync(client, "paul@ecole.test")).StatusCode);
    }

    [Fact]
    public async Task Requests_FromOnePlace_AreLimited()
    {
        using var client = await app.ClientAsync();
        for (var i = 0; i < RequestLimits.MessagesPerWindow; i++) Assert.Equal(HttpStatusCode.Accepted, (await AskResetAsync(client, $"inconnu{i}@ecole.test")).StatusCode);
        var response = await AskResetAsync(client, "encore@ecole.test");
        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        Assert.Contains("Trop d", await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task PasswordReset_ReplacesThePasswordAndEndsTheOtherSessions()
    {
        using var anne = await app.TeacherAsync(Email);
        using var client = await app.ClientAsync();
        Assert.Equal(HttpStatusCode.Accepted, (await AskResetAsync(client, Email)).StatusCode);
        await WaitForMessageAsync();
        var link = app.Mailbox.LastLink(Email);
        Assert.Equal(HttpStatusCode.BadRequest, (await ResetAsync(client, link, "court")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await ResetAsync(client, link, OtherPassword)).StatusCode);
        Assert.Equal("Anne", (await client.JsonAsync("/api/session")).GetProperty("firstName").GetString());
        // A link serves once.
        Assert.Equal(HttpStatusCode.BadRequest, (await ResetAsync(client, link, SchoolApp.Password)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAsync(client)).StatusCode);
        app.Clock.Advance(TimeSpan.FromMinutes(2));
        Assert.Equal(HttpStatusCode.Unauthorized, (await anne.GetAsync("/api/classrooms")).StatusCode);
    }

    [Fact]
    public async Task PasswordReset_OfAnUnknownOrClosedAccount_SendsNothingAndAnswersTheSame()
    {
        using var anne = await app.TeacherAsync(Email);
        using var admin = await app.ClientAsync(SchoolApp.AdminEmail);
        (await admin.PutAsJsonAsync($"/api/teachers/{await anne.IdAsync()}", new { firstName = "Anne", lastName = "Martin", email = Email, isActive = false })).EnsureSuccessStatusCode();
        using var client = await app.ClientAsync();
        Assert.Equal(HttpStatusCode.Accepted, (await AskResetAsync(client, "inconnu@ecole.test")).StatusCode);
        Assert.Equal(HttpStatusCode.Accepted, (await AskResetAsync(client, Email)).StatusCode);
        Assert.Equal(HttpStatusCode.Accepted, (await AskResetAsync(client, SchoolApp.AdminEmail)).StatusCode);
        await WaitForMessageAsync();
        Assert.Equal(SchoolApp.AdminEmail, Assert.Single(app.Mailbox.Messages).To);
    }

    [Fact]
    public async Task PasswordReset_AlsoConfirmsTheAddress()
    {
        using var client = await app.ClientAsync();
        await SignUpAsync(client);
        await AskResetAsync(client, Email);
        await WaitForMessageAsync(2);
        Assert.Equal(HttpStatusCode.NoContent, (await ResetAsync(client, app.Mailbox.LastLink(Email), OtherPassword)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(client, OtherPassword)).StatusCode);
    }

    [Fact]
    public async Task ConfirmationLink_CannotReplaceThePassword()
    {
        using var client = await app.ClientAsync();
        await SignUpAsync(client);
        Assert.Equal(HttpStatusCode.BadRequest, (await ResetAsync(client, app.Mailbox.LastLink(Email), OtherPassword)).StatusCode);
    }

    [Fact]
    public async Task PasswordReset_WithoutMail_IsRefused()
    {
        using var silent = new SchoolApp { MailKey = "" };
        using var client = await silent.ClientAsync();
        Assert.False((await client.JsonAsync("/api/account/options")).GetProperty("canResetPassword").GetBoolean());
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await AskResetAsync(client, Email)).StatusCode);
    }

    [Fact]
    public async Task Deletion_RemovesTheClassesTheCopiesAndThePhotosOfTheTeacherOnly()
    {
        using var anne = await app.TeacherAsync(Email);
        using var paul = await app.TeacherAsync("paul@ecole.test");
        foreach (var teacher in new[] { anne, paul })
        {
            var (_, assignment, students) = await teacher.ClassAsync();
            (await teacher.SendPageAsync(assignment, students[0], SchoolRequests.Jpeg)).EnsureSuccessStatusCode();
        }

        (await anne.PostAsync("/api/guides/example", null)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.BadRequest, (await DeleteAccountAsync(anne, "faux")).StatusCode);
        Assert.Equal(1, (await anne.JsonAsync("/api/home")).GetProperty("classrooms").GetArrayLength());

        Assert.Equal(HttpStatusCode.NoContent, (await DeleteAccountAsync(anne)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anne.GetAsync("/api/classrooms")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAsync(anne)).StatusCode);
        Assert.Single(Directory.GetFiles(app.StoragePath));
        Assert.Equal(1, (await paul.JsonAsync("/api/classrooms")).GetArrayLength());
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal((1, 2, 1), (await db.Classrooms.CountAsync(), await db.Students.CountAsync(), await db.Submissions.CountAsync()));
    }

    [Fact]
    public async Task Deletion_OfAHeadOrTheAdministrator_IsRefused()
    {
        using var head = await app.HeadAsync("chef@ecole.test");
        using var admin = await app.ClientAsync(SchoolApp.AdminEmail);
        Assert.Equal(HttpStatusCode.Conflict, (await DeleteAccountAsync(head)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await DeleteAccountAsync(admin)).StatusCode);
    }

    private static Task<HttpResponseMessage> SignUpAsync(HttpClient client, string email = Email, string password = SchoolApp.Password) =>
        client.PostAsJsonAsync("/api/account", new { firstName = "Anne", lastName = "Martin", email, password });

    private static Task<HttpResponseMessage> LoginAsync(HttpClient client, string password = SchoolApp.Password) =>
        client.PostAsJsonAsync("/api/session", new { email = Email, password, remember = false });

    private static Task<HttpResponseMessage> AskResetAsync(HttpClient client, string email) => client.PostAsJsonAsync("/api/account/password-reset", new { email });

    private static Task<HttpResponseMessage> ResetAsync(HttpClient client, (string UserId, string Token) link, string password) =>
        client.PutAsJsonAsync("/api/account/password", new { link.UserId, link.Token, password });

    private static Task<HttpResponseMessage> OpenLinkAsync(HttpClient client, (string UserId, string Token) link, string password) =>
        client.PostAsJsonAsync("/api/account/confirmation", new { link.UserId, link.Token, password });

    private static async Task<HttpResponseMessage> DeleteAccountAsync(HttpClient client, string password = SchoolApp.Password)
    {
        using var request = new HttpRequestMessage(HttpMethod.Delete, "/api/account") { Content = JsonContent.Create(new { password }) };
        return await client.SendAsync(request);
    }

    private Task<HttpResponseMessage> ConfirmAsync(HttpClient client, string password = SchoolApp.Password) => OpenLinkAsync(client, app.Mailbox.LastLink(Email), password);

    /// <summary>The message about a forgotten password leaves after the answer.</summary>
    private async Task WaitForMessageAsync(int count = 1)
    {
        for (var i = 0; i < 100 && app.Mailbox.Messages.Count < count; i++) await Task.Delay(50);
        Assert.Equal(count, app.Mailbox.Messages.Count);
    }
}
