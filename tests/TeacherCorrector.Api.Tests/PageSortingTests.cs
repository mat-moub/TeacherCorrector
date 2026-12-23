using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;
using TeacherCorrector.Api.Credits;
using TeacherCorrector.Api.Foundry;
using TeacherCorrector.Api.Reading;

namespace TeacherCorrector.Api.Tests;

/// <summary>What is not the pupil's text is set aside: shown to the teacher, but neither checked nor graded.</summary>
public sealed class PageSortingTests
{
    [Fact]
    public async Task WordsAroundTheText_AreSetAside_AndNotGraded()
    {
        using var app = new SchoolApp();
        app.MainReader.Lines = ["Dictée Zoé", "11 Le chat dort."];
        app.SecondReader.Lines = ["Zoé", "Le chat dort."];
        app.Sorter.Outside = ["Dictée", "Zoé", "11"];
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var (assignment, student, page) = await ReadCopyAsync(app, anne);

        var lines = (await anne.JsonAsync($"/api/pages/{page}/reading")).GetProperty("lines");
        Assert.Equal(["Le", "chat", "dort."], lines.EnumerateArray().SelectMany(l => l.EnumerateArray()).Where(w => !w.GetProperty("isSetAside").GetBoolean()).Select(w => w.GetProperty("text").GetString()));

        // "11" is still doubtful, but nobody has to check it.
        Assert.Equal(HttpStatusCode.NoContent, (await anne.PutAsJsonAsync($"/api/pages/{page}/reading", new { isChecked = true, lines })).StatusCode);
        var grading = await (await anne.PostAsync($"/api/assignments/{assignment}/students/{student}/grading", null)).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Empty(grading.GetProperty("outside").EnumerateArray());
        Assert.Equal(20m, grading.GetProperty("score").GetDecimal());
    }

    [Fact]
    public async Task WithoutTheChatModel_TheWholePageIsKept()
    {
        using var app = new SchoolApp();
        app.MainReader.Lines = app.SecondReader.Lines = ["Zoé", "Le chat"];
        app.Sorter.Failure = new HttpRequestException("over the quota");
        using var anne = await app.TeacherAsync("anne@ecole.test");
        var (_, _, page) = await ReadCopyAsync(app, anne);
        var reading = await anne.JsonAsync($"/api/pages/{page}/reading");
        Assert.Equal("Done", reading.GetProperty("status").GetString());
        Assert.All(reading.GetProperty("lines").EnumerateArray().SelectMany(l => l.EnumerateArray()), w => Assert.False(w.GetProperty("isSetAside").GetBoolean()));
    }

    [Fact]
    public async Task Sorter_ShowsThePhotoAndTheNumberedWords_AndReturnsNumbers()
    {
        using var azure = Answering("""{\"firstName\":\" Zoé \",\"lastName\":null,\"lines\":[{\"line\":0,\"kind\":\"Around\",\"outside\":[]},{\"line\":1,\"kind\":\"Mixed\",\"outside\":[3,0,99]},{\"line\":2,\"kind\":\"Text\",\"outside\":[4]}]}""");
        var parts = await SortAsync(azure);
        Assert.Equal(new PupilName("Zoé", ""), parts.Name);
        // Numbers from another line, or on a line that is all text, are the model's mistakes: the words stay.
        Assert.Equal([0, 1, 3], parts.Outside.Order());
        using var body = JsonDocument.Parse(azure.Body);
        var content = body.RootElement.GetProperty("input")[0].GetProperty("content");
        Assert.Contains("Ligne 0 : [0]Zoé [1]CE2\nLigne 1 : [2]Le [3]A\nLigne 2 : [4]cha", content[0].GetProperty("text").GetString(), StringComparison.Ordinal);
        Assert.StartsWith("data:image/jpeg;base64,", content[1].GetProperty("image_url").GetString(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("""{\"firstName\":null,\"lastName\":\"Petit\",\"lines\":[]}""", "Petit")]
    [InlineData("""{\"firstName\":\"\",\"lastName\":\"?\",\"lines\":[]}""", null)]
    public async Task Name_IsKeptOnlyWhenItWasRead(string answer, string? firstName)
    {
        using var azure = Answering(answer);
        Assert.Equal(firstName, (await SortAsync(azure)).Name?.FirstName);
    }

    [Theory]
    [InlineData("""{\"firstName\":null,\"lastName\":null,\"lines\":[]}""")]
    [InlineData("pas du JSON")]
    public async Task ChatTokens_AreCounted_EvenWhenTheAnswerCannotBeUsed(string answer)
    {
        using var azure = new FakeAzure("""{"output":[{"content":[{"text":"ANSWER"}]}],"usage":{"input_tokens":3000,"output_tokens":500}}"""
            .Replace("ANSWER", answer, StringComparison.Ordinal));
        using var http = azure.Client();
        var meter = new AiMeter(Options.Create(new CreditOptions()));
        var chat = new ChatModel(http, Options.Create(new FoundryOptions { Endpoint = "https://reading.test", ApiKey = "test-key" }), meter);

        await Record.ExceptionAsync(() => new ChatPageSorter(chat).SortAsync(new(() => new MemoryStream(SchoolRequests.Jpeg), "image/jpeg"), [], CancellationToken.None));

        // 3000 tokens at 0.10 euro a million, 500 at 0.50.
        Assert.Equal(550, meter.Take());
    }

    private static async Task<PageParts> SortAsync(FakeAzure azure)
    {
        using var http = azure.Client();
        var chat = new ChatModel(http, Options.Create(new FoundryOptions { Endpoint = "https://reading.test", ApiKey = "test-key" }), new(Options.Create(new CreditOptions())));
        IReadOnlyList<IReadOnlyList<ReadWord>> lines = [Line("Zoé", "CE2"), Line("Le", "A"), Line("cha")];
        return await new ChatPageSorter(chat).SortAsync(new(() => new MemoryStream(SchoolRequests.Jpeg), "image/jpeg"), lines, CancellationToken.None);
    }

    private static IReadOnlyList<ReadWord> Line(params string[] words) => [.. words.Select(w => new ReadWord(w, null, false))];

    private static FakeAzure Answering(string text) =>
        new("""{"output":[{"type":"message","content":[{"type":"output_text","text":"ANSWER"}]}]}""".Replace("ANSWER", text, StringComparison.Ordinal));

    private static async Task<(int Assignment, int Student, int Page)> ReadCopyAsync(SchoolApp app, HttpClient teacher)
    {
        var (_, assignment, students) = await teacher.ClassAsync();
        (await teacher.SendPageAsync(assignment, students[0], SchoolRequests.Jpeg)).EnsureSuccessStatusCode();
        await app.ReadNextAsync();
        var copy = (await teacher.JsonAsync($"/api/assignments/{assignment}")).GetProperty("copies")[0];
        return (assignment, students[0], copy.GetProperty("pageIds")[0].GetInt32());
    }
}
