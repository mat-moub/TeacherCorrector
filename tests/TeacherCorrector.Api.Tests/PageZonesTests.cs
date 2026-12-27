using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TeacherCorrector.Api.Data;
using TeacherCorrector.Api.Reading;

namespace TeacherCorrector.Api.Tests;

/// <summary>What happens when a teacher changes how a page of maths was cut.</summary>
public sealed class PageZonesTests
{
    private static readonly WordPlace Top = new(0, 0, 1, 0.5);
    private static readonly WordPlace Bottom = new(0, 0.5, 1, 0.5);
    private static readonly WordPlace BottomLeft = new(0, 0.5, 0.5, 0.5);
    private static readonly PageZone First = new(ZoneKind.Answers, "1", Top);
    private static readonly PageZone Second = new(ZoneKind.Answers, "2", Bottom);

    [Fact]
    public async Task ChangedZone_IsReadAgain_AndTheOthersKeepTheirCorrections()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var copy = await ReadCopyAsync(app, anne);
        Assert.Equal("1a) 3 + 4 = 7|2a) 5 + 4 = 8", await TextAsync(anne, copy));
        await CorrectAsync(anne, copy, "7", "6");
        (await anne.PostAsync(copy.Grading, null)).EnsureSuccessStatusCode();
        var (calls, credits) = (app.MathsReader.Calls, await CreditsAsync(anne));

        app.MathsReader.Page = new(null, [new("a", "5 + 4 = 9", true)]);
        app.MathsSecondReader.Lines = ["5 + 4 = 9"];
        app.MathsSecondReader.Place = new(0.5, 0.5, 0.2, 0.2);
        Assert.Equal(HttpStatusCode.NoContent, (await ChangeAsync(anne, copy, First, Second with { Place = BottomLeft })).StatusCode);

        Assert.Equal("1a) 3 + 4 = 6|2a) 5 + 4 = 9", await TextAsync(anne, copy));
        // One credit for each of the two readers.
        Assert.Equal((calls + 1, credits - 2), (app.MathsReader.Calls, await CreditsAsync(anne)));
        Assert.Equal("blue", DrawnPhoto.ColorAt(new(() => new MemoryStream(app.MathsSecondReader.Photo), "image/jpeg"), 0.9, 0.1));

        // The place in the zone is told on the page. What was read replaces the former text there too, so that it can be gone back to.
        var reading = await ReadingAsync(anne, copy);
        Assert.Equal(new(0.25, 0.75, 0.1, 0.1), reading.GetProperty("lines")[1][1].GetProperty("place").Deserialize<WordPlace>(JsonSerializerOptions.Web));
        Assert.Equal("1a) 3 + 4 = 7|2a) 5 + 4 = 9", Show(reading.GetProperty("original")));
        Assert.Equal(2, (await (await anne.PostAsync(copy.Grading, null)).Content.ReadFromJsonAsync<JsonElement>()).GetProperty("counted").GetInt32());
        Assert.Equal([Bottom, BottomLeft], new[] { "foundZones", "zones" }.Select(zones => reading.GetProperty(zones)[1].GetProperty("place").Deserialize<WordPlace>(JsonSerializerOptions.Web)));
    }

    [Fact]
    public async Task ZoneToIgnore_TakesItsTextAway_WithoutAnyCredit()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var copy = await ReadCopyAsync(app, anne);
        var (calls, credits) = (app.MathsReader.Calls, await CreditsAsync(anne));
        (await ChangeAsync(anne, copy, First, Second with { Kind = ZoneKind.Around })).EnsureSuccessStatusCode();
        Assert.Equal("1a) 3 + 4 = 7", await TextAsync(anne, copy));

        // The same zones again change nothing: the page stays checked.
        await CorrectAsync(anne, copy, "7", "7", isChecked: true);
        (await ChangeAsync(anne, copy, Second with { Kind = ZoneKind.Around }, First)).EnsureSuccessStatusCode();
        Assert.Equal("Checked", (await ReadingAsync(anne, copy)).GetProperty("status").GetString());
        Assert.Equal((calls, credits), (app.MathsReader.Calls, await CreditsAsync(anne)));
    }

    [Fact]
    public async Task ZoneAroundWhatOnlyTheSecondReaderSaw_ReadsItForGood()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        app.ZoneFinder.Zones = new(null, [First]);
        app.MathsReader.Page = new(null, [new("a", "3 + 4 = 7", true)]);
        app.MathsSecondReader.Lines = ["3 + 4 = 7", "5 + 4 = 3"];
        app.MathsSecondReader.Place = new(0.1, 0.7, 0.1, 0.1);
        var copy = await SendCopyAsync(app, anne);
        Assert.Equal("1a) 3 + 4 = 7|5? +? 4? =? 3?", await TextAsync(anne, copy));

        app.MathsReader.Page = new(null, [new("a", "5 + 4 = 9", true)]);
        app.MathsSecondReader.Lines = ["5 + 4 = 9"];
        (await ChangeAsync(anne, copy, First, Second)).EnsureSuccessStatusCode();
        Assert.Equal("1a) 3 + 4 = 7|2a) 5 + 4 = 9", await TextAsync(anne, copy));
    }

    /// <summary>The end of a line is often cut. The teacher sees the frame that was really read.</summary>
    [Fact]
    public async Task ZoneOfAnswers_GoesToTheNextOne_OrToTheEdge()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        app.ZoneFinder.Zones = new(null, [new(ZoneKind.Answers, "1", new(0, 0, 0.3, 0.5)), new(ZoneKind.FilledSheet, null, new(0.6, 0.1, 0.3, 0.2)), new(ZoneKind.Answers, "2", new(0.1, 0.5, 0.3, 0.5))]);
        var zones = (await ReadingAsync(anne, await SendCopyAsync(app, anne))).GetProperty("zones").EnumerateArray().Select(z => z.GetProperty("place").Deserialize<WordPlace>(JsonSerializerOptions.Web));
        Assert.Equal([new(0, 0, 0.6, 0.5), new(0.6, 0.1, 0.3, 0.2), new(0.1, 0.5, 0.9, 0.5)], zones);
    }

    /// <summary>Without a place, a line that only the second reader saw goes with the zone above it.</summary>
    [Fact]
    public void LineWithoutAPlace_LeavesWithItsZone()
    {
        var kept = Word("9", null, 1);
        var lines = ReadingText.Format([[Word("1", null, 0)], [Word("2", null, null)], [Word("3", new(0.1, 0.6, 0.1, 0.1), null)], [kept], [Word("8", null, null)]]);
        var changed = First with { Place = new(0, 0, 0.9, 0.5) };
        var replaced = ReadingText.Parse(new ZonedLines([First, Second], [changed, Second], new Dictionary<int, IReadOnlyList<IReadOnlyList<ReadWord>>> { [0] = [[Word("7", null, 0)]] }).Replace(lines));
        Assert.Equal(["3", "7", "9", "8"], replaced.Select(line => line[0].Text));

        static ReadWord Word(string text, WordPlace? place, int? zone) => new(text, null, false, Place: place, Zone: zone);
    }

    /// <summary>What was read there cannot be told apart from the rest: the new zones take the place of the whole text.</summary>
    [Fact]
    public async Task PageReadBeforeZonesWereKept_IsReadAgainWhole()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var copy = await ReadCopyAsync(app, anne);
        using (var scope = app.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var lines = ReadingText.Format([[new("3", null, false), new("=", null, false), new("3", null, false)]]);
            await db.PageReadings.ExecuteUpdateAsync(set => set.SetProperty(r => r.Zones, (string?)null).SetProperty(r => r.FoundZones, (string?)null).SetProperty(r => r.Lines, lines));
        }

        Assert.Equal(WordPlace.WholePhoto, (await ReadingAsync(anne, copy)).GetProperty("zones")[0].GetProperty("place").Deserialize<WordPlace>(JsonSerializerOptions.Web));
        app.MathsReader.Page = new(null, [new("a", "5 + 4 = 8", true)]);
        app.MathsSecondReader.Lines = ["5 + 4 = 8"];
        (await ChangeAsync(anne, copy, Second)).EnsureSuccessStatusCode();
        Assert.Equal("2a) 5 + 4 = 8", await TextAsync(anne, copy));
    }

    [Fact]
    public async Task ZonesThatCannotBeRead_AreRefused()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var copy = await ReadCopyAsync(app, anne);
        var calls = app.MathsReader.Calls;
        PageZone[][] refused =
        [
            [],
            [First with { Kind = ZoneKind.BlankSheet }],
            [First with { Place = new(0, 0, 0, 0.5) }],
            [First with { Exercise = "deux" }],
            [.. Enumerable.Range(0, 9).Select(i => First with { Place = new(0, i * 0.1, 1, 0.1) })]
        ];
        foreach (var zones in refused) Assert.Equal(HttpStatusCode.BadRequest, (await ChangeAsync(anne, copy, zones)).StatusCode);
        Assert.Equal(calls, app.MathsReader.Calls);
    }

    [Fact]
    public async Task ReadingThatFails_ChangesNothing()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var copy = await ReadCopyAsync(app, anne);
        app.MathsReader.Failure = new HttpRequestException("over the quota");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await ChangeAsync(anne, copy, First, Second with { Place = BottomLeft })).StatusCode);
        Assert.Equal("1a) 3 + 4 = 7|2a) 5 + 4 = 8", await TextAsync(anne, copy));
    }

    /// <summary>The first reading spends all of it. A frame to ignore costs nothing, and can still be changed.</summary>
    [Fact]
    public async Task WithoutCredit_NothingIsReadAgain()
    {
        using var app = new SchoolApp { WeeklyBudget = 0.005m };
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var copy = await ReadCopyAsync(app, anne);
        var calls = app.MathsReader.Calls;
        Assert.Equal(HttpStatusCode.Conflict, (await ChangeAsync(anne, copy, First, Second with { Place = BottomLeft })).StatusCode);
        Assert.Equal((calls, "1a) 3 + 4 = 7|2a) 5 + 4 = 8"), (app.MathsReader.Calls, await TextAsync(anne, copy)));
        Assert.Equal(HttpStatusCode.NoContent, (await ChangeAsync(anne, copy, First, Second with { Kind = ZoneKind.Around })).StatusCode);
    }

    [Fact]
    public async Task ZonesChangedInTheMeantime_AreNotOverwritten()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var copy = await ReadCopyAsync(app, anne);
        app.MathsSecondReader.Meanwhile = async () => (await ChangeAsync(anne, copy, Second)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Conflict, (await ChangeAsync(anne, copy, First, Second with { Place = BottomLeft })).StatusCode);
        Assert.Equal("2a) 5 + 4 = 8", await TextAsync(anne, copy));
    }

    [Fact]
    public async Task ApprovedScore_KeepsItsZones()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var copy = await ReadCopyAsync(app, anne);
        (await anne.PostAsync(copy.Grading, null)).EnsureSuccessStatusCode();
        (await anne.PutAsync($"{copy.Grading}/approval", null)).EnsureSuccessStatusCode();
        var calls = app.MathsReader.Calls;
        Assert.Equal(HttpStatusCode.Conflict, (await ChangeAsync(anne, copy, First, Second with { Place = BottomLeft })).StatusCode);
        Assert.Equal(calls, app.MathsReader.Calls);
    }

    [Fact]
    public async Task DictationOrUnreadPage_HasNoZones()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        app.MainReader.Lines = app.SecondReader.Lines = ["Le chat dort."];
        var (_, dictation, students) = await anne.ClassAsync();
        (await anne.SendPageAsync(dictation, students[0], DrawnPhoto.Jpeg())).EnsureSuccessStatusCode();
        await app.ReadNextAsync();
        var copy = await FindCopyAsync(anne, dictation, students[0]);
        Assert.Equal(JsonValueKind.Null, (await ReadingAsync(anne, copy)).GetProperty("zones").ValueKind);
        Assert.Equal(HttpStatusCode.Conflict, (await ChangeAsync(anne, copy, First)).StatusCode);

        var unread = await SendCopyAsync(app, anne, isRead: false);
        Assert.Equal(HttpStatusCode.Conflict, (await ChangeAsync(anne, unread, First)).StatusCode);
    }

    [Fact]
    public async Task Zones_WithoutASession_OrOfAnotherTeachersCopy_AreRefused()
    {
        using var app = new SchoolApp();
        using var anne = await app.TeacherAsync("anne@ecole.test");
        using var paul = await app.TeacherAsync("paul@ecole.test");
        using var nobody = await app.ClientAsync();
        var copy = await ReadCopyAsync(app, anne);
        Assert.Equal(HttpStatusCode.NotFound, (await ChangeAsync(paul, copy, First)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await ChangeAsync(nobody, copy, First)).StatusCode);
    }

    /// <summary>A copy with two zones, whose answers are each read alone.</summary>
    private static Task<ZonedCopy> ReadCopyAsync(SchoolApp app, HttpClient teacher)
    {
        app.ZoneFinder.Zones = new(null, [First, Second]);
        app.MathsReader.Parts.Enqueue(new(null, [new("a", "3 + 4 = 7", true)]));
        app.MathsReader.Parts.Enqueue(new(null, [new("a", "5 + 4 = 8", true)]));
        app.MathsSecondReader.Lines = ["3 + 4 = 7", "5 + 4 = 8"];
        return SendCopyAsync(app, teacher);
    }

    private static async Task<ZonedCopy> SendCopyAsync(SchoolApp app, HttpClient teacher, bool isRead = true)
    {
        var (classroom, _, students) = await teacher.ClassAsync();
        var assignment = await teacher.CreateAsync("/api/assignments",
            new { title = "Maths 1", kind = "Maths", givenOn = "2026-12-01", referenceText = "1a) 3 + 4 = 7\n2a) 5 + 4 = 9", maxScore = 20, classroomId = classroom });
        (await teacher.SendPageAsync(assignment, students[0], DrawnPhoto.Jpeg())).EnsureSuccessStatusCode();
        if (isRead) Assert.True(await app.ReadNextAsync());
        return await FindCopyAsync(teacher, assignment, students[0]);
    }

    private static async Task<ZonedCopy> FindCopyAsync(HttpClient teacher, int assignment, int student)
    {
        var page = (await teacher.JsonAsync($"/api/assignments/{assignment}")).GetProperty("copies").EnumerateArray().SelectMany(c => c.GetProperty("pageIds").EnumerateArray()).Single().GetInt32();
        return new($"/api/pages/{page}", $"/api/assignments/{assignment}/students/{student}/maths-grading");
    }

    private static Task<HttpResponseMessage> ChangeAsync(HttpClient teacher, ZonedCopy copy, params PageZone[] zones) =>
        teacher.PutAsJsonAsync($"{copy.Page}/zones", new { zones = zones.Select(z => new { kind = z.Kind.ToString(), exercise = z.Exercise, place = z.Place }) });

    private static Task<JsonElement> ReadingAsync(HttpClient teacher, ZonedCopy copy) => teacher.JsonAsync($"{copy.Page}/reading");

    private static async Task<decimal> CreditsAsync(HttpClient teacher) => (await teacher.JsonAsync("/api/credits")).GetProperty("remaining").GetDecimal();

    private static async Task CorrectAsync(HttpClient teacher, ZonedCopy copy, string text, string corrected, bool isChecked = false)
    {
        var lines = Lines((await ReadingAsync(teacher, copy)).GetProperty("lines")).Select(line => line.Select(w => w.Text == text ? w with { Text = corrected } : w));
        (await teacher.PutAsJsonAsync($"{copy.Page}/reading", new { lines, isChecked })).EnsureSuccessStatusCode();
    }

    private static async Task<string> TextAsync(HttpClient teacher, ZonedCopy copy) => Show((await ReadingAsync(teacher, copy)).GetProperty("lines"));

    private static List<List<ReadWord>> Lines(JsonElement lines) => lines.Deserialize<List<List<ReadWord>>>(JsonSerializerOptions.Web)!;

    private static string Show(JsonElement lines) => string.Join('|', Lines(lines).Select(line => string.Join(' ', line.Select(w => w.IsDoubtful ? $"{w.Text}?" : w.Text))));

    /// <param name="Page">The address of its only page.</param>
    /// <param name="Grading">The address of its grading.</param>
    private sealed record ZonedCopy(string Page, string Grading);
}
