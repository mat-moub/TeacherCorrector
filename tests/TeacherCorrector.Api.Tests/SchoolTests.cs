using System.Net;
using System.Net.Http.Json;
using TeacherCorrector.Api.Services;

namespace TeacherCorrector.Api.Tests;

public sealed class SchoolTests : IDisposable
{
    private readonly SchoolApp app = new();

    public void Dispose() => app.Dispose();

    [Fact]
    public async Task OtherTeachersData_IsNotReachable()
    {
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var (classroom, assignment, students) = await anne.ClassAsync();
        (await anne.SendPageAsync(assignment, students[0], SchoolRequests.Jpeg)).EnsureSuccessStatusCode();
        var page = (await anne.JsonAsync($"/api/assignments/{assignment}")).GetProperty("copies")[0].GetProperty("pageIds")[0].GetInt32();

        using var paul = await app.TeacherAsync("paul@ecole.test");
        Assert.Empty((await paul.JsonAsync("/api/classrooms")).EnumerateArray());
        Assert.Empty((await paul.JsonAsync("/api/students")).EnumerateArray());
        Assert.Empty((await paul.JsonAsync("/api/assignments")).EnumerateArray());
        HttpResponseMessage[] refusals =
        [
            await paul.GetAsync($"/api/assignments/{assignment}"),
            await paul.GetAsync($"/api/pages/{page}/image"),
            await paul.DeleteAsync($"/api/pages/{page}"),
            await paul.DeleteAsync($"/api/assignments/{assignment}"),
            await paul.DeleteAsync($"/api/students/{students[0]}"),
            await paul.DeleteAsync($"/api/classrooms/{classroom}"),
            await paul.SendPageAsync(assignment, students[0], SchoolRequests.Jpeg),
            await paul.PostAsJsonAsync($"/api/classrooms/{classroom}/students", new[] { new { firstName = "A", lastName = "B" } })
        ];
        Assert.All(refusals, r => Assert.Equal(HttpStatusCode.NotFound, r.StatusCode));

        using var admin = await app.ClientAsync(SchoolApp.AdminEmail);
        Assert.Single((await admin.JsonAsync("/api/classrooms")).EnumerateArray());
    }

    [Fact]
    public async Task Teacher_CannotGiveAClassToSomeoneElse()
    {
        using var admin = await app.ClientAsync(SchoolApp.AdminEmail);
        var adminId = (await admin.JsonAsync("/api/session")).GetProperty("id").GetString();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        await anne.CreateAsync("/api/classrooms", new { name = "CP", level = "CP", teacherId = adminId });
        Assert.Single((await anne.JsonAsync("/api/classrooms")).EnumerateArray());
    }

    [Fact]
    public async Task Pages_AreFiledUnderTheStudent_AndCounted()
    {
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var (_, assignment, students) = await anne.ClassAsync();
        (await anne.SendPageAsync(assignment, students[0], SchoolRequests.Jpeg)).EnsureSuccessStatusCode();
        (await anne.SendPageAsync(assignment, students[0], SchoolRequests.Jpeg)).EnsureSuccessStatusCode();

        var detail = await anne.JsonAsync($"/api/assignments/{assignment}");
        Assert.Equal(1, detail.GetProperty("assignment").GetProperty("received").GetInt32());
        Assert.Equal(2, detail.GetProperty("assignment").GetProperty("students").GetInt32());
        var copy = detail.GetProperty("copies")[0];
        Assert.Equal("Bernard", copy.GetProperty("lastName").GetString());
        Assert.Equal("Received", copy.GetProperty("status").GetString());
        Assert.Equal(2, copy.GetProperty("pageIds").GetArrayLength());

        var image = await anne.GetAsync($"/api/pages/{copy.GetProperty("pageIds")[0].GetInt32()}/image");
        Assert.Equal("image/jpeg", image.Content.Headers.ContentType?.MediaType);
        Assert.Equal(SchoolRequests.Jpeg, await image.Content.ReadAsByteArrayAsync());
    }

    [Fact]
    public async Task LastPageDeleted_RemovesTheCopyAndItsFile()
    {
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var (_, assignment, students) = await anne.ClassAsync();
        (await anne.SendPageAsync(assignment, students[0], SchoolRequests.Jpeg)).EnsureSuccessStatusCode();
        var page = (await anne.JsonAsync($"/api/assignments/{assignment}")).GetProperty("copies")[0].GetProperty("pageIds")[0].GetInt32();

        (await anne.DeleteAsync($"/api/pages/{page}")).EnsureSuccessStatusCode();
        Assert.Equal(0, (await anne.JsonAsync($"/api/assignments/{assignment}")).GetProperty("assignment").GetProperty("received").GetInt32());
        Assert.Empty(Directory.GetFiles(app.StoragePath));
    }

    [Theory]
    [InlineData("students")]
    [InlineData("assignments")]
    public async Task Deletion_TakesTheCopiesAndTheirFiles(string what)
    {
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var (_, assignment, students) = await anne.ClassAsync();
        (await anne.SendPageAsync(assignment, students[0], SchoolRequests.Jpeg)).EnsureSuccessStatusCode();

        (await anne.DeleteAsync($"/api/{what}/{(what == "students" ? students[0] : assignment)}")).EnsureSuccessStatusCode();
        Assert.Empty(Directory.GetFiles(app.StoragePath));
    }

    [Fact]
    public async Task Page_ThatIsNotAnImage_IsRefused()
    {
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var (_, assignment, students) = await anne.ClassAsync();
        var response = await anne.SendPageAsync(assignment, students[0], "<html>bonjour</html>"u8.ToArray());
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Page_ForAStudentOfAnotherClass_IsRefused()
    {
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var (_, assignment, _) = await anne.ClassAsync();
        var (_, _, others) = await anne.ClassAsync();
        Assert.Equal(HttpStatusCode.BadRequest, (await anne.SendPageAsync(assignment, others[0], SchoolRequests.Jpeg)).StatusCode);
    }

    [Fact]
    public async Task Classroom_WithStudents_CannotBeDeleted()
    {
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var (classroom, _, _) = await anne.ClassAsync();
        Assert.Equal(HttpStatusCode.Conflict, (await anne.DeleteAsync($"/api/classrooms/{classroom}")).StatusCode);
    }

    [Fact]
    public void ImageFormat_ReadsTheSignature()
    {
        Assert.Equal("image/jpeg", ImageFormat.Detect(SchoolRequests.Jpeg));
        Assert.Equal("image/webp", ImageFormat.Detect("RIFF1234WEBP"u8));
        Assert.Null(ImageFormat.Detect([]));
    }
}
