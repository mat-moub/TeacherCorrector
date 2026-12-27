using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using TeacherCorrector.Api.Grading;

namespace TeacherCorrector.Api.Tests;

/// <summary>The expected answers of a maths assignment, proposed from a photo.</summary>
public sealed class AnswerKeyTests
{
    private const string PhotoPath = "/api/answer-key/photo";

    [Fact]
    public async Task Photo_GivesTheQuestions_AndIsNotKept()
    {
        using var app = new SchoolApp();
        app.ExerciseReader.Lines = [new(ExerciseLineKind.Question, "1a", false, "18/3", "6"), new(ExerciseLineKind.Question, "1b", true, "25 - 8")];
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var draft = await (await anne.SendPhotoAsync(PhotoPath)).EnsureSuccessStatusCode().Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("1a) 18/3 = 6\n1b*) 25 - 8 = 17", draft.GetProperty("text").GetString());
        Assert.Equal([("1a", "Photo"), ("1b", "Computed")],
            draft.GetProperty("questions").EnumerateArray().Select(q => (q.GetProperty("label").GetString(), q.GetProperty("source").GetString())));
        Assert.Empty(Directory.GetFiles(app.StoragePath));
    }

    [Fact]
    public async Task Photo_ThatGivesNothing_IsExplained()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        Assert.Equal(HttpStatusCode.BadRequest, (await anne.SendPhotoAsync(PhotoPath, "bonjour"u8.ToArray())).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await anne.SendPhotoAsync(PhotoPath)).StatusCode);
        app.ExerciseReader.Failure = new HttpRequestException("over the quota");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await anne.SendPhotoAsync(PhotoPath)).StatusCode);
    }

    [Fact]
    public async Task Photo_IsPaidByThePersonAsking_AndRefusedWithoutCredit()
    {
        using var app = new SchoolApp { WeeklyBudget = 0.005m };
        app.ExerciseReader.Lines = [new(ExerciseLineKind.Question, "1a", false, "18/3", "6")];
        using var anne = await app.TeacherAsync("anne@ecole.test");
        Assert.Equal(HttpStatusCode.OK, (await anne.SendPhotoAsync(PhotoPath)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await anne.SendPhotoAsync(PhotoPath)).StatusCode);
    }

    [Fact]
    public async Task Photo_IsOnlyReadForATeacher_WhenReadingIsSetUp()
    {
        using var app = new SchoolApp { ReadingKey = "" };
        using var visitor = await app.ClientAsync();
        Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.SendPhotoAsync(PhotoPath)).StatusCode);
        using var anne = await app.TeacherAsync("anne@ecole.test");
        Assert.Equal(HttpStatusCode.Conflict, (await anne.SendPhotoAsync(PhotoPath)).StatusCode);
    }
}
