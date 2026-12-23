using System.Net;
using System.Net.Http.Json;
using TeacherCorrector.Api.Services;

namespace TeacherCorrector.Api.Tests;

/// <summary>What the administrator does with the schools: opening them, naming who heads them, removing them.</summary>
public sealed class SchoolManagementTests : IDisposable
{
    private readonly SchoolApp app = new();

    public void Dispose() => app.Dispose();

    [Fact]
    public async Task FirstAdministrator_HeadsAFirstSchool()
    {
        using var admin = await app.ClientAsync(SchoolApp.AdminEmail);
        Assert.True((await admin.JsonAsync("/api/session")).GetProperty("isHead").GetBoolean());
        Assert.Equal("École principale", (await admin.JsonAsync("/api/school")).GetProperty("name").GetString());
    }

    [Fact]
    public async Task Schools_AreManagedByTheAdministratorOnly()
    {
        using var head = await app.HeadAsync("rose@ecole.test");
        var headId = await head.IdAsync();
        HttpResponseMessage[] refusals =
        [
            await head.GetAsync("/api/schools"),
            await head.PostAsJsonAsync("/api/schools", new { name = "École", headId }),
            await head.PutAsJsonAsync("/api/schools/1", new { name = "École", headId }),
            await head.DeleteAsync("/api/schools/1"),
            // Neither the accounts nor the credits are those of the school.
            await head.GetAsync("/api/teachers"),
            await head.PostAsJsonAsync($"/api/teachers/{headId}/credits", new { credits = 100 })
        ];
        Assert.All(refusals, r => Assert.Equal(HttpStatusCode.Forbidden, r.StatusCode));
    }

    [Fact]
    public async Task Head_Replaced_LosesTheClassesAtOnce_AndStaysInTheSchool()
    {
        using var admin = await app.ClientAsync(SchoolApp.AdminEmail);
        using var anne = await app.TeacherAsync("anne@ecole.test");
        await anne.ClassAsync();
        using var paul = await app.TeacherAsync("paul@ecole.test", inSchool: false);
        await paul.ClassAsync();
        var school = (await admin.JsonAsync("/api/schools"))[0].GetProperty("id").GetInt32();

        (await admin.PutAsJsonAsync($"/api/schools/{school}", new { name = "École des Tilleuls", headId = await paul.IdAsync() })).EnsureSuccessStatusCode();

        Assert.Equal(0, (await admin.JsonAsync("/api/classrooms")).GetArrayLength());
        Assert.Equal(2, (await paul.JsonAsync("/api/classrooms")).GetArrayLength());
        Assert.True((await paul.JsonAsync("/api/session")).GetProperty("isHead").GetBoolean());
        Assert.False((await admin.JsonAsync("/api/session")).GetProperty("isHead").GetBoolean());
        Assert.Equal("École des Tilleuls", (await admin.JsonAsync("/api/school")).GetProperty("name").GetString());
        Assert.Equal(3, (await paul.JsonAsync("/api/school/teachers")).GetArrayLength());
    }

    [Fact]
    public async Task Head_IsAnActiveAccount_ThatHeadsNoOtherSchool()
    {
        using var admin = await app.ClientAsync(SchoolApp.AdminEmail);
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var anneId = await anne.IdAsync();
        (await admin.PutAsJsonAsync($"/api/teachers/{anneId}", new { firstName = "Anne", lastName = "Martin", email = "anne@ecole.test", isActive = false })).EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.BadRequest, await OpenAsync(admin, "inconnu"));
        Assert.Equal(HttpStatusCode.BadRequest, await OpenAsync(admin, anneId));
        Assert.Equal(HttpStatusCode.Conflict, await OpenAsync(admin, await admin.IdAsync()));
        Assert.Equal(1, (await admin.JsonAsync("/api/schools")).GetArrayLength());
    }

    [Fact]
    public async Task School_IsRemovedOnceItsHeadIsAlone_WhoKeepsTheirClasses()
    {
        using var admin = await app.ClientAsync(SchoolApp.AdminEmail);
        using var head = await app.HeadAsync("rose@ecole.test");
        using var anne = await app.TeacherAsync("anne@ecole.test", inSchool: false);
        await head.ClassAsync();
        (await anne.JoinAsync(await head.SchoolCodeAsync())).EnsureSuccessStatusCode();
        var headId = await head.IdAsync();
        var school = (await admin.JsonAsync("/api/schools")).EnumerateArray().Single(s => s.GetProperty("headId").GetString() == headId).GetProperty("id").GetInt32();

        Assert.Equal(HttpStatusCode.Conflict, (await admin.DeleteAsync($"/api/schools/{school}")).StatusCode);
        (await anne.DeleteAsync("/api/school")).EnsureSuccessStatusCode();
        (await admin.DeleteAsync($"/api/schools/{school}")).EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.NoContent, (await head.GetAsync("/api/school")).StatusCode);
        Assert.Equal(1, (await head.JsonAsync("/api/classrooms")).GetArrayLength());
        Assert.Equal(HttpStatusCode.NotFound, (await admin.DeleteAsync($"/api/schools/{school}")).StatusCode);
    }

    [Fact]
    public async Task Account_OfAHead_CannotBeDeleted()
    {
        using var admin = await app.ClientAsync(SchoolApp.AdminEmail);
        using var head = await app.HeadAsync("rose@ecole.test");
        Assert.Equal(HttpStatusCode.Conflict, (await admin.DeleteAsync($"/api/teachers/{await head.IdAsync()}")).StatusCode);
    }

    [Fact]
    public async Task Account_IsNeverMovedToASchoolByTheAdministrator()
    {
        using var admin = await app.ClientAsync(SchoolApp.AdminEmail);
        using var anne = await app.TeacherAsync("anne@ecole.test", inSchool: false);
        await anne.ClassAsync();
        var schoolId = (await admin.JsonAsync("/api/schools"))[0].GetProperty("id").GetInt32();

        (await admin.PutAsJsonAsync($"/api/teachers/{await anne.IdAsync()}",
            new { firstName = "Anne", lastName = "Martin", email = "anne@ecole.test", schoolId })).EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.NoContent, (await anne.GetAsync("/api/school")).StatusCode);
        Assert.Equal(0, (await admin.JsonAsync("/api/classrooms")).GetArrayLength());
    }

    [Fact]
    public async Task Account_CreatedInAnUnknownSchool_IsRefused()
    {
        using var admin = await app.ClientAsync(SchoolApp.AdminEmail);
        var response = await admin.PostAsJsonAsync("/api/teachers",
            new { firstName = "Anne", lastName = "Martin", email = "anne@ecole.test", password = SchoolApp.Password, schoolId = 999 });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public void Code_IsShortAndHasNoLookAlikes()
    {
        var codes = Enumerable.Range(0, 200).Select(_ => SchoolCode.Create()).ToList();
        Assert.All(codes, code => Assert.Matches("^[BCDFGHJKMNPQRSTVWXZ2-9]{4}-[BCDFGHJKMNPQRSTVWXZ2-9]{4}$", code));
        Assert.Equal(codes.Count, codes.Distinct().Count());
    }

    [Theory]
    [InlineData("7K2M-9QXD")]
    [InlineData("7k2m9qxd")]
    [InlineData(" 7K2M 9QXD ")]
    [InlineData("7k2m – 9qxd")]
    public void Code_TypedByHand_IsRecognized(string typed) => Assert.Equal("7K2M-9QXD", SchoolCode.Normalize(typed));

    private static async Task<HttpStatusCode> OpenAsync(HttpClient admin, string headId) =>
        (await admin.PostAsJsonAsync("/api/schools", new { name = "École des Tilleuls", headId })).StatusCode;
}
