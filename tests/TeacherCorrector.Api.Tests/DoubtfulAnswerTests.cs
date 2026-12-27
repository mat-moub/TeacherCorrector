using TeacherCorrector.Api.Grading;
using TeacherCorrector.Api.Reading;

namespace TeacherCorrector.Api.Tests;

/// <summary>Which doubts of the reading change the verdict on an answer. The others are never shown.</summary>
public sealed class DoubtfulAnswerTests
{
    private const string Key = "1a 3 + 4 = 7\n1b 3 + 1/4 = 13/4";

    [Theory]
    [InlineData("3?8 + 4 = 7", "Expected True")]
    [InlineData("3 + 4 = 5?6", "OtherResult False")]
    [InlineData("3 + 4 =? 7", "Expected True")]
    [InlineData("3 + 4 = 7 +! 2!", "Expected True")]
    public void DoubtThatChangesNothing_IsNotShown(string line, string expected) => Assert.Equal(expected, Show(Grade($"1a) {line}")[0]));

    [Fact]
    public void OneThatTheSecondReaderTakesForSeven_IsNoDoubt() => Assert.Equal("Expected True", Show(Grade("1b) 3 + 1/4 = 13/4?73/4")[1]));

    [Theory]
    [InlineData("1a) 3 + 4 = 7?9", "Expected  [3 + 4 = 9]")]
    [InlineData("1a) 3 + 4 = 9?7", "OtherResult  [3 + 4 = 7]")]
    [InlineData("1a) 3 + 4 = 7?", "Expected  []")]
    [InlineData("1a) 3? +? 4? =? 7?", "Expected  []")]
    [InlineData("1a) 3 + 4 = 5?7 +! 2!", "OtherResult  [3 + 4 = 7]")]
    public void DoubtThatChangesTheVerdict_IsLeftToTheTeacher(string line, string expected) => Assert.Equal(expected, Show(Grade(line)[0]));

    /// <summary>Neither doubt alone would make the answer right.</summary>
    [Fact]
    public void DoubtsOfSeveralLines_AreTriedTogether() =>
        Assert.Equal("OtherResult  [3 + 4 = 2 + 5\n= 7]", Show(Grade("1a) 3 + 4 = 2 + 6?5", "= 8?7")[0]));

    [Fact]
    public void RightAnswer_IsNotSpoiledByALineOfTheSecondReader()
    {
        var maths = MathsGrader.Grade(Lines(["1a) 3 + 4 = 7", "3! +! 4! =! 9!"]), AnswerKey.Parse(Key), false);
        Assert.Equal("Expected True", Show(maths.Questions[0]));
        Assert.Equal(["3 + 4 = 9"], maths.Outside);
    }

    [Fact]
    public void WrongAnswer_ThatTheSecondReaderSawRight_IsLeftToTheTeacher() =>
        Assert.Equal("OtherResult  [3 + 4 = 7]", Show(Grade("1a) 3 + 4 = 9", "3! +! 4! =! 7!")[0]));

    [Theory]
    [InlineData("3! +! 4! =! 7!", "Expected  []")]
    [InlineData("3! +! 4! =! 9!", "OtherResult  []")]
    public void AnswerThatOnlyTheSecondReaderSaw_IsNeverDecidedAlone(string line, string expected)
    {
        var question = Grade(line)[0];
        Assert.Equal(expected, Show(question));
        Assert.NotNull(question.Written);
    }

    /// <summary>With too many doubts to try them all together, each one is still looked at.</summary>
    [Fact]
    public void AnswerFullOfDoubts_IsStillJudged()
    {
        var zeros = string.Concat(Enumerable.Repeat("+ 0?1 ", 12));
        Assert.Equal($"Expected  [3 + 4 = 7 {zeros.Replace("0?1", "0", StringComparison.Ordinal)}= 9]", Show(Grade($"1a) 3 + 4 = 7 {zeros}= 7?9")[0]));
    }

    [Fact]
    public void SettledDoubt_IsNotAskedAgain() => Assert.Equal("Expected True", Show(Grade("1a) 3 + 4 = 7#9")[0]));

    private static IReadOnlyList<GradedQuestion> Grade(params string[] lines) =>
        MathsGrader.Grade(Lines(lines), AnswerKey.Parse(Key), false).Questions;

    private static IReadOnlyList<CopyLine> Lines(string[] lines) => CopyLine.Read([(1, ReadingText.Format(lines.Select(line => line.Split(' ').Select(Word))))]);

    /// <summary>"7?" is doubtful, "7?9" when the second reader saw 9, "7#9" once the teacher settled it, and "7!" when the second reader alone saw it.</summary>
    private static ReadWord Word(string word) => word.Split('?', '#') switch
    {
        [var text, ""] => new(text, null, true),
        [var text, var other] => new(text, other, word.Contains('?', StringComparison.Ordinal), WasDoubtful: word.Contains('#', StringComparison.Ordinal)),
        _ when word.EndsWith('!') => new(word[..^1], null, true, IsExtra: true),
        _ => new(word, null, false)
    };

    private static string Show(GradedQuestion question) => $"{question.Finding} {question.IsRight}{(question.OtherReading is { } other ? $" [{other}]" : "")}";
}
