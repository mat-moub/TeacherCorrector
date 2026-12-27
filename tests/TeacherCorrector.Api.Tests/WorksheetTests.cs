using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using TeacherCorrector.Api.Grading;
using TeacherCorrector.Api.Reading;

namespace TeacherCorrector.Api.Tests;

/// <summary>An assignment whose pupils do not all have the same worksheet, and the worksheets found on the copies.</summary>
public sealed class WorksheetTests
{
    private const string TwoSheets = "Fiche A\n1a) 3 + 4 = 7\n1b) 5 + 4 = 9\nFiche B\n1a) 6 + 4 = 10\n1b) 8 + 4 = 12";

    [Theory]
    [InlineData("1a) 3 + 4 = 7\n1b) 5 + 4 = 9", ":1a,1b")]
    [InlineData("Fiche A\n1a) 3 + 4 = 7", ":1a")]
    [InlineData(TwoSheets, "A:1a,1b|B:1a,1b")]
    [InlineData("1a) 3 + 4 = 7\nfiche verte :\n1a) 6 + 4 = 10", "A:1a|VERTE:1a")]
    [InlineData("1a) 3 + 4 = 7\nFiche A\n1a) 6 + 4 = 10", "B:1a|A:1a")]
    [InlineData("Fiche A\n1a) 3 + 4 = 7\nFiche B\n1a) 6 + 4 = 10\nFiche A\n1b) 5 + 4 = 9", "A:1a,1b|B:1a")]
    [InlineData("1a) 3 + 4 = 7\nFiche de calcul\n1b) 5 + 4 = 9", ":1a,1b")]
    [InlineData("Fiche A\nFiche B", "")]
    public void Text_GivesItsWorksheets(string text, string expected) =>
        Assert.Equal(expected, string.Join('|', Worksheet.Parse(text).Select(s => $"{s.Name}:{string.Join(',', s.Questions.Select(q => q.Label))}")));

    [Fact]
    public async Task Copy_IsGradedWithTheWorksheetItsCalculationsComeFrom()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var copy = await CheckedCopyAsync(app, anne, new("1a", "6 + 4 = 10", true), new("1b", "8 + 4 = 11", true));
        var grading = await GradingAsync(await anne.PostAsync(copy.Address, null));
        Assert.Equal(("B", true, "True|False", "A,B"), Show(grading));
        Assert.Equal(["A", "A", "B", "B"], (await anne.JsonAsync($"/api/assignments/{copy.Assignment}")).GetProperty("questions").EnumerateArray().Select(q => q.GetProperty("sheet").GetString()));
    }

    /// <summary>The pupil only wrote results: the worksheet glued beside them tells which one it is.</summary>
    [Fact]
    public async Task WorksheetGluedOnTheCopy_TellsWhichOneItIs()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var copy = await CheckedCopyAsync(app, anne, new("1a", "7", true), new("1b", "9", true), new("", "6 + 4 =", false));
        Assert.Equal(("B", true, "False|False", "A,B"), Show(await GradingAsync(await anne.PostAsync(copy.Address, null))));
    }

    [Fact]
    public async Task UnknownWorksheet_IsProposed_ThenChosenByTheTeacher()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var copy = await CheckedCopyAsync(app, anne, new("1a", "10", true), new("1b", "12", true));
        Assert.Equal(("B", false, "True|True", "A,B"), Show(await GradingAsync(await anne.PostAsync(copy.Address, null))));
        Assert.Equal(HttpStatusCode.Conflict, (await anne.PutAsync($"{copy.Address}/approval", null)).StatusCode);

        Assert.Equal(HttpStatusCode.BadRequest, (await ChooseAsync(anne, copy, "C")).StatusCode);
        Assert.Equal(("A", true, "False|False", "A,B"), Show(await GradingAsync(await ChooseAsync(anne, copy, "A"))));
        Assert.Equal(("B", true, "True|True", "A,B"), Show(await GradingAsync(await ChooseAsync(anne, copy, "B"))));
        (await anne.PutAsync($"{copy.Address}/approval", null)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Conflict, (await ChooseAsync(anne, copy, "A")).StatusCode);
    }

    [Fact]
    public async Task Worksheets_AreFoundOnTheCopies_AndNotSaved()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        app.ZoneFinder.Zones = new(null, [new(ZoneKind.Answers, null, new(0, 0, 1, 0.5)), new(ZoneKind.BlankSheet, null, new(0, 0.5, 1, 0.5))]);
        app.ExerciseReader.Lines = [new(ExerciseLineKind.Question, "1a", false, "6 + 4"), new(ExerciseLineKind.Question, "1b", true, "8 + 4")];
        var copy = await CheckedCopyAsync(app, anne, new("1a", "6 + 4 = 10", true), new("1b", "8 + 4 = 11", true));

        var drafts = await (await FindAsync(anne, copy.Assignment)).EnsureSuccessStatusCode().Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("1a) 6 + 4 = 10\n1b*) 8 + 4 = 12", Assert.Single(drafts.EnumerateArray()).GetProperty("text").GetString());
        Assert.Equal("blue", DrawnPhoto.ColorAt(app.ExerciseReader.Photo!, 0.25, 0.5));
        Assert.Equal(TwoSheets, (await anne.JsonAsync($"/api/assignments/{copy.Assignment}")).GetProperty("referenceText").GetString());

        app.ExerciseReader.Failure = new HttpRequestException("over the quota");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await FindAsync(anne, copy.Assignment)).StatusCode);
    }

    [Fact]
    public async Task CopiesWithoutAnyWorksheet_AreExplained()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var (_, dictation, _) = await anne.ClassAsync();
        Assert.Equal(HttpStatusCode.Conflict, (await FindAsync(anne, dictation)).StatusCode);
        var copy = await CheckedCopyAsync(app, anne, new("1a", "6 + 4 = 10", true), new("1b", "8 + 4 = 11", true));
        Assert.Equal(HttpStatusCode.Conflict, (await FindAsync(anne, copy.Assignment)).StatusCode);
    }

    [Fact]
    public async Task Worksheets_AreOnlyForTheTeacherOfTheClass()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        using var paul = await app.TeacherAsync("paul@ecole.test");
        using var nobody = await app.ClientAsync();
        var copy = await CheckedCopyAsync(app, anne, new MathsLine("1a", "10", true));
        await anne.PostAsync(copy.Address, null);
        foreach (var (client, status) in new[] { (paul, HttpStatusCode.NotFound), (nobody, HttpStatusCode.Unauthorized) })
        {
            Assert.Equal(status, (await FindAsync(client, copy.Assignment)).StatusCode);
            Assert.Equal(status, (await ChooseAsync(client, copy, "A")).StatusCode);
        }
    }

    [Fact]
    public void Pages_AreGroupedByWorksheet_TheOneWithAPrintedSheetFirst()
    {
        var pages = new[]
        {
            ("only answers", Lines(false, "3 + 4 = 8", "5 + 4 = 9")), ("glued sheet", Lines(true, "3 + 4 =", "5 + 4 =", "2 + 2 =")),
            ("other sheet", Lines(false, "6 + 4 = 10", "8 + 4 = 12", "3 + 4 = 7", "9 + 9 = 18")), ("nothing", Lines(false, "Bonjour", "12"))
        };
        Assert.Equal(["glued sheet,only answers", "other sheet"], WorksheetCopies.Group(pages).Select(g => string.Join(',', g)));

        static string Lines(bool isPrinted, params string[] lines) => ReadingText.Format(lines.Select(l => l.Split(' ').Select(w => new ReadWord(w, null, false, isPrinted))));
    }

    private static async Task<Copy> CheckedCopyAsync(SchoolApp app, HttpClient teacher, params MathsLine[] lines)
    {
        app.MathsReader.Page = new(null, lines);
        app.MathsSecondReader.Lines = [.. lines.Select(l => l.Text)];
        var (classroom, _, students) = await teacher.ClassAsync();
        var assignment = await teacher.CreateAsync("/api/assignments", new { title = "Maths", kind = "Maths", givenOn = "2026-12-01", referenceText = TwoSheets, maxScore = 10, classroomId = classroom });
        (await teacher.SendPageAsync(assignment, students[0], DrawnPhoto.Jpeg())).EnsureSuccessStatusCode();
        await app.ReadNextAsync();
        var page = (await teacher.JsonAsync($"/api/assignments/{assignment}")).GetProperty("copies").EnumerateArray().SelectMany(c => c.GetProperty("pageIds").EnumerateArray()).Single().GetInt32();
        var read = (await teacher.JsonAsync($"/api/pages/{page}/reading")).GetProperty("lines");
        (await teacher.PutAsJsonAsync($"/api/pages/{page}/reading", new { lines = read, isChecked = true })).EnsureSuccessStatusCode();
        return new(assignment, $"/api/assignments/{assignment}/students/{students[0]}/maths-grading");
    }

    private static Task<HttpResponseMessage> FindAsync(HttpClient client, int assignment) => client.PostAsync($"/api/assignments/{assignment}/answer-key", null);

    private static Task<HttpResponseMessage> ChooseAsync(HttpClient client, Copy copy, string sheet) => client.PutAsJsonAsync($"{copy.Address}/sheet", new { sheet });

    private static async Task<JsonElement> GradingAsync(HttpResponseMessage response) => await response.EnsureSuccessStatusCode().Content.ReadFromJsonAsync<JsonElement>();

    private static (string? Sheet, bool IsSure, string Verdicts, string Sheets) Show(JsonElement grading) =>
        (grading.GetProperty("sheet").GetString(), grading.GetProperty("isSheetSure").GetBoolean(),
            string.Join('|', grading.GetProperty("questions").EnumerateArray().Select(q => q.GetProperty("isRight").ToString())),
            string.Join(',', grading.GetProperty("sheets").EnumerateArray().Select(s => s.GetString())));

    private sealed record Copy(int Assignment, string Address);
}
