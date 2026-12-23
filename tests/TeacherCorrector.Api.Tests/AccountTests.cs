using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace TeacherCorrector.Api.Tests;

public sealed class AccountTests : IDisposable
{
    private readonly SchoolApp app = new();

    public void Dispose() => app.Dispose();

    [Fact]
    public async Task Administrator_IsCreatedAtStartup_AndSignsIn()
    {
        using var client = await app.ClientAsync(SchoolApp.AdminEmail);
        Assert.True((await client.JsonAsync("/api/session")).GetProperty("isAdministrator").GetBoolean());

        (await client.DeleteAsync("/api/session")).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.NoContent, (await client.GetAsync("/api/session")).StatusCode);
    }

    [Theory]
    [InlineData(SchoolApp.AdminEmail, "mauvais-mot-de-passe")]
    [InlineData("inconnu@ecole.test", SchoolApp.Password)]
    public async Task Login_WrongCredentials_IsRefused(string email, string password)
    {
        using var client = await app.ClientAsync();
        var response = await client.PostAsJsonAsync("/api/session", new { email, password, remember = false });
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_AfterFiveFailures_IsLocked()
    {
        using var client = await app.ClientAsync();
        for (var i = 0; i < 5; i++)
            await client.PostAsJsonAsync("/api/session", new { email = SchoolApp.AdminEmail, password = "faux", remember = false });
        var response = await client.PostAsJsonAsync("/api/session", new { email = SchoolApp.AdminEmail, password = SchoolApp.Password, remember = false });
        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
    }

    [Theory]
    [InlineData("/api/classrooms")]
    [InlineData("/api/home")]
    [InlineData("/api/students")]
    [InlineData("/api/assignments")]
    [InlineData("/api/teachers")]
    [InlineData("/api/pages/1/image")]
    [InlineData("/api/school")]
    [InlineData("/api/school/teachers")]
    [InlineData("/api/schools")]
    public async Task SchoolData_WithoutSession_IsRefused(string path)
    {
        using var client = await app.ClientAsync();
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(path)).StatusCode);
    }

    [Theory]
    [InlineData("POST", "/api/school/preview")]
    [InlineData("PUT", "/api/school")]
    [InlineData("DELETE", "/api/school")]
    [InlineData("POST", "/api/school/code")]
    [InlineData("DELETE", "/api/school/teachers/1")]
    [InlineData("POST", "/api/schools")]
    [InlineData("PUT", "/api/schools/1")]
    [InlineData("DELETE", "/api/schools/1")]
    [InlineData("DELETE", "/api/account")]
    public async Task SchoolChange_WithoutSession_IsRefused(string method, string path)
    {
        using var client = await app.ClientAsync();
        using var request = new HttpRequestMessage(new HttpMethod(method), path) { Content = JsonContent.Create(new { code = "7K2M-9QXD", name = "École", headId = "1", password = SchoolApp.Password }) };
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.SendAsync(request)).StatusCode);
    }

    [Fact]
    public async Task Change_WithoutOurHeader_IsRefused()
    {
        using var client = app.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        var response = await client.PostAsJsonAsync("/api/session", new { email = SchoolApp.AdminEmail, password = SchoolApp.Password });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Teacher_CannotManageTeachers()
    {
        using var teacher = await app.TeacherAsync("anne@ecole.test");
        Assert.Equal(HttpStatusCode.Forbidden, (await teacher.GetAsync("/api/teachers")).StatusCode);
    }

    [Fact]
    public async Task Teacher_Deactivated_CannotSignIn()
    {
        using var teacher = await app.TeacherAsync("anne@ecole.test");
        var id = (await teacher.JsonAsync("/api/session")).GetProperty("id").GetString();
        using var admin = await app.ClientAsync(SchoolApp.AdminEmail);
        (await admin.PutAsJsonAsync($"/api/teachers/{id}",
            new { firstName = "Anne", lastName = "Martin", email = "anne@ecole.test", isActive = false })).EnsureSuccessStatusCode();

        using var client = await app.ClientAsync();
        var response = await client.PostAsJsonAsync("/api/session", new { email = "anne@ecole.test", password = SchoolApp.Password, remember = false });
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Teacher_WithClasses_CannotBeDeleted()
    {
        using var teacher = await app.TeacherAsync("anne@ecole.test");
        await teacher.ClassAsync();
        var id = (await teacher.JsonAsync("/api/session")).GetProperty("id").GetString();
        using var admin = await app.ClientAsync(SchoolApp.AdminEmail);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.DeleteAsync($"/api/teachers/{id}")).StatusCode);
    }

    [Fact]
    public async Task Password_Changed_ReplacesTheOldOne()
    {
        using var teacher = await app.TeacherAsync("anne@ecole.test");
        (await teacher.PutAsJsonAsync("/api/session/password",
            new { currentPassword = SchoolApp.Password, newPassword = "un-autre-mot-de-passe" })).EnsureSuccessStatusCode();
        using var client = await app.ClientAsync();
        var response = await client.PostAsJsonAsync("/api/session", new { email = "anne@ecole.test", password = SchoolApp.Password, remember = false });
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
