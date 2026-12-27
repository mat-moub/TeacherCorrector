using System.Net;
using Microsoft.Extensions.Options;
using TeacherCorrector.Api.Credits;
using TeacherCorrector.Api.Foundry;
using TeacherCorrector.Api.Grading;

namespace TeacherCorrector.Api.Tests;

/// <summary>How the expected answers are written from the exercises read on a photo.</summary>
public sealed class AnswerKeyRulesTests
{
    [Theory]
    [InlineData("18/3", "6 u car 3 x 6 = 18", "18/3 = 6 u")]
    [InlineData("17/5", "3 u + 2/5", "17/5 = 3 u + 2/5")]
    [InlineData("17/5 = … u + …/5", "3 u + 2/5", "17/5 = 3 u + 2/5")]
    [InlineData("3 + 1/4 =", "12/4 + 1/4 = 13/4", "3 + 1/4 = 13/4")]
    [InlineData("6 x … = 42", "7", "6 x 7 = 42")]
    public void AnswerWorthItsCalculation_IsTakenFromThePhoto(string text, string answer, string expected) =>
        Assert.Equal((expected, AnswerSource.Photo), Find(text, answer));

    [Theory]
    [InlineData("18/3", "5", "18/3 = 6")]
    [InlineData("3 + 1/4", "4/4", "3 + 1/4 = 13/4")]
    [InlineData("17/5", "3 u + 1/5", "17/5 = 3 + 2/5")]
    [InlineData("1/5 + 1/5", "2/10", "1/5 + 1/5 = 2/5")]
    [InlineData("2 + 1/4", "2 + 1/4", "2 + 1/4 = 9/4")]
    public void WrongAnswer_IsReplacedByTheResult_WrittenTheSameWay(string text, string answer, string expected) =>
        Assert.Equal((expected, AnswerSource.Replaced), Find(text, answer));

    [Theory]
    [InlineData("125 + 48", "125 + 48 = 173")]
    [InlineData("3,5 + 1,25", "3,5 + 1,25 = 4,75")]
    [InlineData("0,02 + 0,03", "0,02 + 0,03 = 0,05")]
    [InlineData("1/4 + 1/4", "1/4 + 1/4 = 2/4")]
    [InlineData("1/2 x 1/2", "1/2 x 1/2 = 1/4")]
    public void MissingAnswer_IsComputed(string text, string expected) => Assert.Equal((expected, AnswerSource.Computed), Find(text, null));

    [Theory]
    [InlineData("17/5")]
    [InlineData("23 : 7")]
    [InlineData("0,1 : 3")]
    [InlineData("3 - 5")]
    [InlineData("3 paquets de 12")]
    [InlineData("6 x … = 42", "8")]
    public void AnswerThatCanBeWrittenInSeveralWays_IsLeftToTheTeacher(string text, string? answer = null)
    {
        var (equality, source) = Find(text, answer);
        Assert.Equal(AnswerSource.Missing, source);
        Assert.Contains("…", equality, StringComparison.Ordinal);
        Assert.Empty(AnswerKey.Parse($"1a) {equality}"));
    }

    /// <summary>The dots of a blank worksheet were read as an answer, and the question was left out of the grading.</summary>
    [Theory]
    [InlineData("… u + …/5")]
    [InlineData("... u + .../5")]
    public void BlanksOfTheWorksheet_AreNotAnAnswer(string answer)
    {
        var draft = AnswerKeyDraft.Write([Question("1a", "17/5", answer), Question("1b", "18/3", answer)]);
        Assert.Equal("1a) 17/5 = …\n1b) 18/3 = 6", draft.Text);
        Assert.Equal([AnswerSource.Missing, AnswerSource.Computed], draft.Questions.Select(q => q.Source));
    }

    [Fact]
    public void AnswerThatCannotBeComputed_IsKeptToBeVerified_UnlessTheTeacherMarkedItWrong()
    {
        Assert.Equal(("23 : 7 = 3 reste 2", AnswerSource.Unverified), Find("23 : 7", "3 reste 2"));
        Assert.Equal(AnswerSource.Missing, ExpectedEquality.Find(Question("1a", "23 : 7", "3 reste 1") with { IsMarkedWrong = true }, false).Source);
    }

    [Fact]
    public void CalculationWithWords_IsNeverComputed() => Assert.Equal(("3 paquets de 12 = 36", AnswerSource.Unverified), Find("3 paquets de 12", "36"));

    [Fact]
    public void CorrectionOfTheTeacher_ComesFirst() =>
        Assert.Equal(("23 : 7 = 3 reste 2", AnswerSource.Unverified),
            ExpectedEquality.Find(Question("1a", "23 : 7", "3 reste 1") with { Correction = "3 reste 2", IsMarkedWrong = true }, false));

    [Fact]
    public void Draft_KeepsTheWording_AndIsUnderstoodAsItIs()
    {
        var draft = AnswerKeyDraft.Write([
            new(ExerciseLineKind.Wording, "", false, "1. Décompose\ncomme dans l'exemple :"),
            new(ExerciseLineKind.Example, "", false, "7/3", "2 + 1/3"),
            Question("1a", "17/5"),
            Question("1.B", "23/4") with { IsStarred = true },
            new(ExerciseLineKind.Wording, "", false, "2. Calcule :"),
            Question("2a", "31/6")]);
        Assert.Equal("1. Décompose comme dans l'exemple :\nex : 7/3 = 2 + 1/3\n1a) 17/5 = 3 + 2/5\n1b*) 23/4 = 5 + 3/4\n2. Calcule :\n2a) 31/6 = …", draft.Text);
        Assert.Equal([new("1a", AnswerSource.Computed), new("1b", AnswerSource.Computed), new("2a", AnswerSource.Missing)], draft.Questions);
        Assert.Equal([("1a", false), ("1b", true)], AnswerKey.Parse(draft.Text).Select(q => (q.Label, q.IsStarred)));
    }

    [Fact]
    public void EveryQuestion_HasItsOwnLabel()
    {
        var draft = AnswerKeyDraft.Write([Question("a", "1 + 1"), Question("a", "1 + 2"), Question("", "1 + 3"), Question("1", "1 + 4"), Question("3 bis", "1 + 5")]);
        Assert.Equal(["a", "2", "3", "1", "4"], draft.Questions.Select(q => q.Label));
        Assert.Equal(5, AnswerKey.Parse(draft.Text).Count);
    }

    [Fact]
    public void WhatTheGradingWouldNotUnderstand_IsPointedOut_AndNoWordingBecomesAQuestion()
    {
        var draft = AnswerKeyDraft.Write([new(ExerciseLineKind.Wording, "", false, "1) 2 + 2 = 4"), Question("1a", "le double de 14", "28")]);
        Assert.Equal(("1a) le double de 14 = 28", AnswerSource.Ungradable), (draft.Text, Assert.Single(draft.Questions).Source));
    }

    [Fact]
    public async Task Photo_IsReadByTheChatModel()
    {
        using var azure = Answering("""{\"lines\":[{\"kind\":\"Question\",\"label\":\"2a\",\"isStarred\":true,\"text\":\"18/3\",\"answer\":\"5\",\"correction\":\"6\",\"isMarkedWrong\":true}]}""");
        Assert.Equal([new(ExerciseLineKind.Question, "2a", true, "18/3", "5", "6", true)], await ReadAsync(azure));
        Assert.Contains("input_image", azure.Body, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("pas du JSON")]
    [InlineData("{}")]
    [InlineData("""{\"lines\":[{\"kind\":\"Question\"}]}""")]
    public async Task UnusableAnswer_IsReported_WithoutItsText(string answer)
    {
        using var azure = Answering(answer);
        Assert.Null((await Assert.ThrowsAsync<HttpRequestException>(() => ReadAsync(azure))).InnerException);
    }

    private static ExerciseLine Question(string label, string text, string? answer = null) => new(ExerciseLineKind.Question, label, false, text, answer);

    private static (string Text, AnswerSource Source) Find(string text, string? answer)
    {
        var isDecomposed = ExpectedEquality.Result(answer) is { } result && AnswerForm.IsDecomposed(MathsExpression.Parse(result));
        return ExpectedEquality.Find(Question("1a", text, answer), isDecomposed);
    }

    private static FakeAzure Answering(string text) =>
        new("""{"output":[{"type":"message","content":[{"type":"output_text","text":"ANSWER"}]}]}""".Replace("ANSWER", text, StringComparison.Ordinal), HttpStatusCode.OK);

    private static async Task<IReadOnlyList<ExerciseLine>> ReadAsync(FakeAzure azure)
    {
        using var http = azure.Client();
        var chat = new ChatModel(http, Options.Create(new FoundryOptions { Endpoint = "https://reading.test", ApiKey = "key" }), new AiMeter(Options.Create(new CreditOptions())));
        return await new ChatExerciseReader(chat).ReadAsync(new(() => new MemoryStream(SchoolRequests.Jpeg), "image/jpeg"), CancellationToken.None);
    }
}
