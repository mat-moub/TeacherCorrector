using TeacherCorrector.Api.Grading;
using TeacherCorrector.Api.Reading;

namespace TeacherCorrector.Api.Tests;

/// <summary>How an answer is found on a copy and compared with the expected one.</summary>
public sealed class MathsGradingRulesTests
{
    [Theory]
    [InlineData("1/3 + 1/3 + 1/3", "1")]
    [InlineData("2 + 3 x 4", "14")]
    [InlineData("(2 + 3) x 4", "20")]
    [InlineData("10 - 2 - 3", "5")]
    [InlineData("0,1 + 0.2", "3/10")]
    [InlineData("12 : 8", "3/2")]
    [InlineData("4 u plus 2/8", "17/4")]
    [InlineData("2 1/4", "9/4")]
    [InlineData("7 fois 8", "56")]
    public void Calculation_IsExact(string text, string expected) => Assert.Equal(Fraction.Parse(expected), Side(text).Value);

    [Theory]
    [InlineData("")]
    [InlineData("3 : 0")]
    [InlineData("5/0")]
    [InlineData("7 reste 2")]
    [InlineData("3 +")]
    [InlineData("(3 + 4")]
    [InlineData("3 ) 4")]
    [InlineData("2 x 3 1/4")]
    [InlineData("50 %")]
    public void WhatCannotBeComputed_HasNoValue(string text) => Assert.Null(Side(text).Value);

    [Theory]
    [InlineData("1a 18/3 = 6", "1a", false)]
    [InlineData("  2 B) 18/3 = 6", "2b", false)]
    [InlineData("3.c) 18/3 = 6", "3c", false)]
    [InlineData("3c* 18/3 = 6", "3c", true)]
    [InlineData("* 3c. 18/3 = 6", "3c", true)]
    [InlineData("3c) ★ 18/3 = 6", "3c", true)]
    [InlineData("a) (2 + 1) x 6 = 18", "a", false)]
    [InlineData("4) 12 + 6 = 18", "4", false)]
    public void Question_IsFoundInTheExpectedAnswers(string line, string label, bool isStarred)
    {
        var question = Assert.Single(AnswerKey.Parse($"Exercice 1 : calcule.\n{line}\nSoigne ton travail."));
        Assert.Equal((label, isStarred, false), (question.Label, question.IsStarred, question.IsDoubtful));
    }

    [Theory]
    [InlineData("Exercice 2 : calcule")]
    [InlineData("ex : 8/4 = 2")]
    [InlineData("6 x 7 = 42")]
    [InlineData("24 = 6 x 4")]
    [InlineData("1.5 + 2 = 3.5")]
    [InlineData("a) 18/3 =")]
    [InlineData("a) 18/3 = ?")]
    public void WordingAndCalculationsWithoutALabel_AreNoQuestion(string line) => Assert.Empty(AnswerKey.Parse(line));

    [Fact]
    public void AnswerThatIsNotWorthItsCalculation_IsPointedOut() =>
        Assert.Equal([false, true, false], AnswerKey.Parse("1a 3 + 4 = 7\n1b 3 + 5 = 7\n1c 23 : 7 = 3 reste 2").Select(q => q.IsDoubtful));

    [Theory]
    [InlineData("3 + 1/4 = 13/4", AnswerFinding.Expected)]
    [InlineData("3 + 1/4 = 12/4 + 1/4 = 13/4", AnswerFinding.Expected)]
    [InlineData("3 + 1/4\n= 13/4", AnswerFinding.Expected)]
    [InlineData("13/4", AnswerFinding.Expected)]
    [InlineData("3 + 1/4 = 13/4 car 3 x 4 = 12", AnswerFinding.Expected)]
    [InlineData("3 x 4 = 12 donc 3 + 1/4 = 13/4", AnswerFinding.Expected)]
    [InlineData("3 + 1/4 = 4/4", AnswerFinding.OtherResult)]
    [InlineData("3 + 1/4 = 13/4 = 14/4", AnswerFinding.OtherResult)]
    [InlineData("3 x 4 = 12 donc 3 + 1/4 = 12/4", AnswerFinding.OtherResult)]
    [InlineData("3 + 1/4 =", AnswerFinding.NoAnswer)]
    [InlineData("3 + 1/4", AnswerFinding.NoAnswer)]
    [InlineData("", AnswerFinding.NoAnswer)]
    [InlineData(null, AnswerFinding.NotFound)]
    [InlineData("3 + 1/4 = 3 1/4", AnswerFinding.OtherForm)]
    [InlineData("3 + 1/4 = 26/8", AnswerFinding.OtherForm)]
    [InlineData("3 + 1/4 = 11/4 + 1/4 = 13/4", AnswerFinding.WrongStep)]
    [InlineData("3 + 1/4 = 13/4 car 3 x 4 = 13", AnswerFinding.WrongStep)]
    [InlineData("2 + 1/4 = 13/4", AnswerFinding.WrongStep)]
    [InlineData("3 + 1/4 = 13/4 14", AnswerFinding.Unclear)]
    [InlineData("3 + 1/4\n12/4 + 1/4 = 13/4", AnswerFinding.Expected)]
    [InlineData("3 = 12/4\n12/4 + 1/4 = 13/4", AnswerFinding.Expected)]
    [InlineData("3 = 11/4\n12/4 + 1/4 = 13/4", AnswerFinding.WrongStep)]
    [InlineData("3 = 12/4\n12/4 + 1/4 = 14/4", AnswerFinding.Unclear)]
    [InlineData("3 x 4 = 12\n12 + 2 = 14", AnswerFinding.Unclear)]
    public void Answer_IsOnlyDecidedWithoutADoubt(string? written, AnswerFinding expected) =>
        Assert.Equal(expected, MathsAnswer.Judge(written, AnswerKey.Parse("1a 3 + 1/4 = 13/4")[0]));

    [Theory]
    [InlineData("23 : 7 = 3 reste 2", AnswerFinding.Expected)]
    [InlineData("23 : 7 = 3 r 2", AnswerFinding.Expected)]
    [InlineData("23 : 7 = 3", AnswerFinding.OtherResult)]
    public void DivisionWithARest_IsCompared(string written, AnswerFinding expected) =>
        Assert.Equal(expected, MathsAnswer.Judge(written, AnswerKey.Parse("1a 23 : 7 = 3 reste 2")[0]));

    [Theory]
    [InlineData(2.50, "2,5")]
    [InlineData(6, "6 u")]
    public void UnitsAndFinalZeros_ChangeNothing(decimal written, string answer) =>
        Assert.Equal(AnswerFinding.Expected, MathsAnswer.Judge(string.Create(System.Globalization.CultureInfo.InvariantCulture, $"= {written}"), AnswerKey.Parse($"1a {answer} + 0 = {answer}")[0]));

    [Fact]
    public void Answers_AreFound_ByTheCalculationThenByTheLabel()
    {
        var maths = Grade("1a 3 + 4 = 7\n1b 5 + 4 = 9\n2a 6 + 4 = 10\n2c 8 + 1 = 9", false,
            "1b) 3 + 4 = 7", "1b) 5 + 5 = 10", "6 + 4 = 10", "c) 9", "a) 1 + 1 = 2");
        Assert.Equal(["3 + 4 = 7", "5 + 5 = 10", "6 + 4 = 10", "9"], maths.Questions.Select(q => q.Written));
        Assert.Equal([true, false, true, true], maths.Questions.Select(q => q.IsRight));
        Assert.Equal(["1 + 1 = 2"], maths.Outside);
    }

    [Fact]
    public void AnswerOnSeveralLines_IsKeptTogether()
    {
        var maths = Grade("1a 3 + 4 = 7\n1b 5 + 4 = 9", false, "1a) 3 + 4", "= 7", "1b) 5 + 4 = 9");
        Assert.Equal("3 + 4\n= 7", maths.Questions[0].Written);
        Assert.Equal([true, true], maths.Questions.Select(q => q.IsRight));
    }

    private const string Fractions = "1a 3/2 = 1 u + 1/2\n1b 7/5 = 1 u + 2/5\n1c 9/6 = 1 u + 3/6";

    [Fact]
    public void AnswersWithoutALabel_AreFoundInTheirOrder() =>
        Assert.Equal("1 u + 1/2 Expected True|1 u + 2/5 Expected True|1 u + 3/6 Expected True", Show(Grade(Fractions, false, "1 u + 1/2", "1 u + 2/5", "1 u + 3/6")));

    /// <summary>Nothing tells that it answers this question: only the right answer leaves no doubt.</summary>
    [Fact]
    public void WrongAnswerWithoutALabel_IsLeftToTheTeacher() =>
        Assert.Equal("1 u + 1/2 Expected True|1 u + 4/5 Unnumbered|1 u + 3/6 Expected True", Show(Grade(Fractions, false, "1 u + 1/2", "1 u + 4/5", "1 u + 3/6")));

    [Fact]
    public void CalculationWithoutALabel_IsFoundByWhatItIsWorth() =>
        Assert.Equal("3 x 1/2 = 1 u + 1/2 Expected True|7 x 1/5 = 1 u + 2/5 Expected True|NotFound False", Show(Grade(Fractions, false, "3 x 1/2 = 1 u + 1/2", "7 x 1/5 = 1 u + 2/5")));

    [Fact]
    public void SameAnswerTwice_AnswersTwoQuestions() =>
        Assert.Equal("6 Expected True|6 Expected True", Show(Grade("1a 18/3 = 6\n1b 24/4 = 6", false, "6", "6")));

    /// <summary>A result alone never takes the place of an answer that has its label.</summary>
    [Fact]
    public void ResultAlone_BeforeALabelledAnswer_StaysOutside()
    {
        var maths = Grade("1a 3 + 4 = 7\n1b 5 + 4 = 9", false, "1a) 7", "15", "1b) 9");
        Assert.Equal(["7", "9"], maths.Questions.Select(q => q.Written));
        Assert.Equal(["15"], maths.Outside);
    }

    [Fact]
    public void StepsOnTheirOwnLines_StayWithTheirQuestion() =>
        Assert.Equal("1 = 6/6\n6/6 + 3/6 = 9/6 Expected True|9 Expected True", Show(Grade("1a 1 + 3/6 = 9/6\n1b 5 + 4 = 9", false, "1a) 1 = 6/6", "6/6 + 3/6 = 9/6", "1b) 9")));

    [Theory]
    [InlineData("8 + 1 = 9", null)]
    [InlineData("Bravo", false)]
    public void MissingAnswer_IsOnlyWrong_WhenNothingElseIsWritten(string rest, bool? expected) =>
        Assert.Equal((AnswerFinding.NotFound, expected), Grade("1a 3 + 4 = 7\n1b 6 + 4 = 10", false, "1a) 7", $"z) {rest}").Questions.Select(q => (q.Finding, q.IsRight)).Last());

    [Fact]
    public void AnswerBesideTheWrongLabel_IsPointedOutForBothQuestions()
    {
        var questions = Grade("1a 3 + 4 = 7\n1b 6 + 4 = 10\n1c 5 + 4 = 9", false, "1a) 10", "1c) 9").Questions;
        Assert.Equal([(AnswerFinding.Misplaced, null, "1b", null), (AnswerFinding.NotFound, null, null, "1a"), (AnswerFinding.Expected, true, null, null)],
            questions.Select(q => (q.Finding, q.IsRight, q.ExpectedBeside, q.WrittenBeside)));
    }

    [Fact]
    public void WrongAnswerToACopiedCalculation_StaysWrong() =>
        Assert.Equal("3 + 4 = 10 OtherResult False|NotFound False", Show(Grade("1a 3 + 4 = 7\n1b 6 + 4 = 10", false, "1a) 3 + 4 = 10")));

    [Fact]
    public void Stars_AreOptional_OnlyWhenTheTeacherSaysSo()
    {
        const string key = "1a 3 + 4 = 7\n1b* 5 + 4 = 9";
        Assert.Equal([false, false], Grade(key, false).Questions.Select(q => q.IsOptional));
        Assert.Equal([false, true], Grade(key, true).Questions.Select(q => q.IsOptional));
    }

    [Theory]
    [InlineData(9, 9, true, 10, 10)]
    [InlineData(9, 9, false, 10, 9)]
    [InlineData(1, 7, false, 10, 1.3)]
    [InlineData(0, 7, true, 20, 1)]
    [InlineData(5, 10, false, 20, 9.5)]
    [InlineData(2, 2, true, 1, 1)]
    public void Score_KeepsOnePointForTheCare(int right, int counted, bool hasCare, int maxScore, decimal expected) =>
        Assert.Equal(expected, MathsScore.Score(right, counted, hasCare, maxScore));

    private static MathsExpression Side(string text) => new(MathsText.Split(text));

    private static GradedMaths Grade(string key, bool areStarsOptional, params string[] lines) =>
        MathsGrader.Grade(CopyLine.Read([(1, ReadingText.Format(lines.Select(l => l.Split(' ').Select(w => new ReadWord(w, null, false)))))]), AnswerKey.Parse(key), areStarsOptional);

    /// <summary>What was found for each question, with its verdict.</summary>
    private static string Show(GradedMaths maths) => string.Join('|', maths.Questions.Select(q => $"{q.Written} {q.Finding} {q.IsRight}".Trim()));
}
