using System.Net;
using Microsoft.Extensions.Options;
using TeacherCorrector.Api.Credits;
using TeacherCorrector.Api.Foundry;
using TeacherCorrector.Api.Grading;

namespace TeacherCorrector.Api.Tests;

/// <summary>The real classifier, in front of made-up answers of the chat model.</summary>
public sealed class ClassifierTests
{
    private static readonly IReadOnlyList<GradedWord> Words = DictationComparison.Compare([.. DictationText.Split("Zoé Le cha a soif").Select(w => new WrittenPart(w, new(1, null), 0, new([0], w, null, false)))], "Le chat a soif.").Words;

    [Fact]
    public async Task Mistake_TakesTheCategoryOfTheAnswer_AndOnlyTheDictationIsSent()
    {
        using var azure = Answering("""{\"mistakes\":[{\"id\":1,\"category\":\"Spelling\"},{\"id\":0,\"category\":\"Homophone\"},{\"id\":99,\"category\":\"Homophone\"}]}""");
        var words = await ClassifyAsync(azure);
        Assert.Equal(MistakeCategory.Spelling, words[1].Mistake!.Category);
        Assert.Null(words[0].Mistake);
        Assert.Contains("cha", azure.Body, StringComparison.Ordinal);
        Assert.DoesNotContain("Zo", azure.Body, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("pas du JSON")]
    [InlineData("""{\"mistakes\":[{\"id\":1,\"category\":\"Autre\"}]}""")]
    [InlineData("{}")]
    public async Task UnusableAnswer_IsReported_WithoutItsText(string answer)
    {
        using var azure = Answering(answer);
        var error = await Assert.ThrowsAsync<HttpRequestException>(() => ClassifyAsync(azure));
        Assert.Null(error.InnerException);
    }

    [Fact]
    public async Task Refusal_IsReported()
    {
        using var azure = new FakeAzure("{}", HttpStatusCode.TooManyRequests);
        await Assert.ThrowsAsync<HttpRequestException>(() => ClassifyAsync(azure));
    }

    private static FakeAzure Answering(string text) =>
        new("""{"output":[{"type":"reasoning"},{"type":"message","content":[{"type":"output_text","text":"ANSWER"}]}]}""".Replace("ANSWER", text, StringComparison.Ordinal));

    private static async Task<IReadOnlyList<GradedWord>> ClassifyAsync(FakeAzure azure)
    {
        using var http = azure.Client();
        return await new ChatMistakeClassifier(new(http, Options.Create(new FoundryOptions { Endpoint = "https://reading.test", ApiKey = "test-key" }), new(Options.Create(new CreditOptions())))).ClassifyAsync(Words, CancellationToken.None);
    }
}
