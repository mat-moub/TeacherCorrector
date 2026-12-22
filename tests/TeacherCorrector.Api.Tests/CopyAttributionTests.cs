using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using TeacherCorrector.Api.Data;
using TeacherCorrector.Api.Reading;

namespace TeacherCorrector.Api.Tests;

/// <summary>Copies sent without a pupil, then given to the one whose name they carry. The class has Zoé Bernard and Adam Petit.</summary>
public sealed class CopyAttributionTests : IDisposable
{
    private readonly SchoolApp app = new();

    public void Dispose() => app.Dispose();

    [Theory]
    [InlineData("zoe", "")]
    [InlineData("Zoé", "Bernard")]
    [InlineData("BERNARD", "Zoé")]
    [InlineData("Zoé", "B")]
    public async Task Copy_WithTheNameOfAPupil_IsGivenToThem(string firstName, string lastName)
    {
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var (_, assignment, students) = await anne.ClassAsync();
        await SendAsync(anne, assignment, new(firstName, lastName));

        var detail = await anne.JsonAsync($"/api/assignments/{assignment}");
        Assert.Empty(detail.GetProperty("unassigned").EnumerateArray());
        Assert.Equal(2, detail.GetProperty("copies").GetArrayLength());
        Assert.Equal(students[0], Received(detail).GetProperty("studentId").GetInt32());
    }

    [Fact]
    public async Task Copy_WithAnUnknownName_AddsThePupilToTheClass()
    {
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var (classroom, assignment, _) = await anne.ClassAsync();
        await SendAsync(anne, assignment, new("Ilyès", ""));

        var detail = await anne.JsonAsync($"/api/assignments/{assignment}");
        Assert.Equal("Ilyès", Received(detail).GetProperty("firstName").GetString());
        Assert.Equal(3, (await anne.JsonAsync($"/api/students?classroomId={classroom}")).GetArrayLength());
    }

    [Fact]
    public async Task Copy_WithACloseName_WaitsForTheTeacher_WithASuggestion()
    {
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var (_, assignment, students) = await anne.ClassAsync();
        await SendAsync(anne, assignment, new("Adem", ""));

        var detail = await anne.JsonAsync($"/api/assignments/{assignment}");
        Assert.Equal(0, detail.GetProperty("assignment").GetProperty("received").GetInt32());
        var waiting = Assert.Single(detail.GetProperty("unassigned").EnumerateArray());
        Assert.Equal("Adem", waiting.GetProperty("firstName").GetString());
        Assert.Equal(students[1], waiting.GetProperty("suggestedStudentId").GetInt32());

        Assert.Equal(HttpStatusCode.OK, (await AssignAsync(anne, waiting, new { studentId = students[1] })).StatusCode);
        detail = await anne.JsonAsync($"/api/assignments/{assignment}");
        Assert.Empty(detail.GetProperty("unassigned").EnumerateArray());
        Assert.Equal(students[1], Received(detail).GetProperty("studentId").GetInt32());
    }

    [Fact]
    public async Task SecondCopy_OfOnePupil_WaitsForTheTeacher_WhoCannotReplaceTheFirst()
    {
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var (_, assignment, students) = await anne.ClassAsync();
        await SendAsync(anne, assignment, new("Zoé", ""));
        await SendAsync(anne, assignment, new("Zoé", ""));

        var waiting = Assert.Single((await anne.JsonAsync($"/api/assignments/{assignment}")).GetProperty("unassigned").EnumerateArray());
        Assert.Equal(HttpStatusCode.Conflict, (await AssignAsync(anne, waiting, new { studentId = students[0] })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await AssignAsync(anne, waiting, new { firstName = "Zoé", lastName = "Durand" })).StatusCode);
        Assert.Equal(2, (await anne.JsonAsync($"/api/assignments/{assignment}")).GetProperty("assignment").GetProperty("received").GetInt32());
    }

    [Fact]
    public async Task Pages_OfOneCopy_StayTogether_WhenOnlyTheFirstHasAName()
    {
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var (_, assignment, _) = await anne.ClassAsync();
        var copy = await SendAsync(anne, assignment, new("Zoé", ""));
        app.Sorter.Name = null;
        (await anne.SendPhotoAsync($"/api/assignments/{assignment}/pages?copyId={copy}")).EnsureSuccessStatusCode();
        await app.ReadNextAsync();
        Assert.Equal(2, Received(await anne.JsonAsync($"/api/assignments/{assignment}")).GetProperty("pageIds").GetArrayLength());
    }

    [Fact]
    public async Task Copy_CannotGoToAPupilOfAnotherClass_NorToNobody()
    {
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var (_, assignment, _) = await anne.ClassAsync();
        var (_, _, others) = await anne.ClassAsync();
        await SendAsync(anne, assignment, null);
        var waiting = Assert.Single((await anne.JsonAsync($"/api/assignments/{assignment}")).GetProperty("unassigned").EnumerateArray());
        Assert.Equal(HttpStatusCode.BadRequest, (await AssignAsync(anne, waiting, new { studentId = others[0] })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await AssignAsync(anne, waiting, new { firstName = " " })).StatusCode);
    }

    [Fact]
    public async Task Copy_WithAnApprovedScore_KeepsItsPupil()
    {
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var (_, assignment, students) = await anne.ClassAsync();
        app.MainReader.Lines = app.SecondReader.Lines = ["Le chat dort."];
        var copy = await SendAsync(anne, assignment, new("Zoé", ""));
        var page = Received(await anne.JsonAsync($"/api/assignments/{assignment}")).GetProperty("pageIds")[0].GetInt32();
        var lines = (await anne.JsonAsync($"/api/pages/{page}/reading")).GetProperty("lines");
        (await anne.PutAsJsonAsync($"/api/pages/{page}/reading", new { isChecked = true, lines })).EnsureSuccessStatusCode();
        var grading = $"/api/assignments/{assignment}/students/{students[0]}/grading";
        (await anne.PostAsync(grading, null)).EnsureSuccessStatusCode();
        (await anne.PutAsync($"{grading}/approval", null)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Conflict, (await anne.PutAsJsonAsync($"/api/copies/{copy}/student", new { studentId = students[1] })).StatusCode);
    }

    [Fact]
    public async Task OtherTeachersCopies_AreNotReachable()
    {
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var (_, assignment, students) = await anne.ClassAsync();
        var copy = await SendAsync(anne, assignment, null);
        using var paul = await app.TeacherAsync("paul@ecole.test");
        using var visitor = await app.ClientAsync();
        foreach (var (client, status) in new[] { (paul, HttpStatusCode.NotFound), (visitor, HttpStatusCode.Unauthorized) })
        {
            Assert.Equal(status, (await client.SendPhotoAsync($"/api/assignments/{assignment}/pages")).StatusCode);
            Assert.Equal(status, (await client.PutAsJsonAsync($"/api/copies/{copy}/student", new { studentId = students[0] })).StatusCode);
        }

        // A copy of another teacher cannot be reached through one's own assignment either.
        var (_, own, _) = await paul.ClassAsync();
        Assert.Equal(HttpStatusCode.NotFound, (await paul.SendPhotoAsync($"/api/assignments/{own}/pages?copyId={copy}")).StatusCode);
    }

    [Fact]
    public async Task DeletedPupil_LeavesNoCopyBehind()
    {
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var (_, assignment, students) = await anne.ClassAsync();
        await SendAsync(anne, assignment, new("Zoé", ""));
        (await anne.DeleteAsync($"/api/students/{students[0]}")).EnsureSuccessStatusCode();
        Assert.Empty((await anne.JsonAsync($"/api/assignments/{assignment}")).GetProperty("unassigned").EnumerateArray());
        Assert.Empty(Directory.GetFiles(app.StoragePath));
    }

    [Theory]
    [InlineData("Jean Paul", "", "Jean-Paul", true)]
    [InlineData("Léo", "", "Léa", false)]
    [InlineData("Léa", "Martin", null, false)]
    [InlineData("Adam", "", "Adam", false)]
    [InlineData("Nour", "", null, false)]
    public void Name_IsCertainOnlyForASinglePupil(string firstName, string lastName, string? expected, bool isCertain)
    {
        Student[] students = [Pupil("Jean-Paul", "Roux"), Pupil("Léa", "Blanc"), Pupil("Adam", "Petit"), Pupil("Adam", "Grand")];
        var match = PupilMatch.Find(new(firstName, lastName), students);
        Assert.Equal((expected, isCertain), (match.Student?.FirstName, match.IsCertain));
    }

    private static Student Pupil(string firstName, string lastName) => new() { FirstName = firstName, LastName = lastName };

    private static JsonElement Received(JsonElement detail) => Assert.Single(detail.GetProperty("copies").EnumerateArray(), c => c.GetProperty("pageIds").GetArrayLength() > 0);

    private static Task<HttpResponseMessage> AssignAsync(HttpClient teacher, JsonElement copy, object student) =>
        teacher.PutAsJsonAsync($"/api/copies/{copy.GetProperty("copyId").GetInt32()}/student", student);

    /// <summary>Sends a page without its pupil, then reads it.</summary>
    /// <returns>The number of the copy.</returns>
    private async Task<int> SendAsync(HttpClient teacher, int assignment, PupilName? name)
    {
        app.Sorter.Name = name;
        var response = await teacher.SendPhotoAsync($"/api/assignments/{assignment}/pages");
        response.EnsureSuccessStatusCode();
        await app.ReadNextAsync();
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("copyId").GetInt32();
    }
}
