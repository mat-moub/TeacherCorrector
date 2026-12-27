using TeacherCorrector.Api.Reading;

namespace TeacherCorrector.Api.Tests;

/// <summary>The rules that compare two readings of a page of maths.</summary>
public sealed class MathsRulesTests
{
    [Theory]
    [InlineData("18/3 = 6. u car 3 x 6 = 18", "18/3 = 6 u car 3 x 6 = 18")]
    [InlineData(@"b. $$\frac{18}{3} = 6$$. u + $$\frac{2}{5}$$ ✓", "b 18/3 = 6 u + 2/5")]
    [InlineData(@"$$3 \times \frac{1}{4} \div 2$$", "3 x 1/4 : 2")]
    [InlineData(@"\dfrac {7} {8}", "7/8")]
    [InlineData(@"$$\begin{array}{l} \text{aire} \\ 12 \end{array}$$ cm²", "aire 12 cm ²")]
    [InlineData("4×5−2 = 18", "4 x 5 - 2 = 18")]
    [InlineData("(3,5 + 1.5) : 2 = 50 %", "( 3,5 + 1.5 ) : 2 = 50 %")]
    [InlineData("quatre-vingt | … | ***", "quatre-vingt")]
    [InlineData("✓ …", "")]
    public void Line_IsCutIntoNumbersSignsAndWords(string line, string expected) => Assert.Equal(expected, string.Join(' ', MathsText.Split(line)));

    [Theory]
    [InlineData("3 + 1/4", true)]
    [InlineData("3 x 4 = 12", true)]
    [InlineData("Mardi 12 janvier 2027", false)]
    [InlineData("Exercice 3 : les 4 opérations", false)]
    [InlineData("+ 1 pour le soin", false)]
    public void Calculation_IsToldFromTheRest(string line, bool expected) => Assert.Equal(expected, MathsText.IsCalculation(line));

    [Fact]
    public void SameNumbers_AreTrusted_WhateverTheWords() =>
        Assert.Equal("2a) 18/3 = 6 unités car 3 x 6 = 18", Show([Question("2a", "18/3 = 6 unités car 3 x 6 = 18")], "a 18/3 = 6 unitis can 3 X 6 = 18"));

    [Fact]
    public void AnotherNumber_IsDoubtful_WithWhatTheSecondReaderSaw() =>
        Assert.Equal("a) 3 + 1/4 = 13/4?73/4", Show([Question("a", "3 + 1/4 = 13/4")], "3 + 1/4 = 73/4"));

    /// <summary>The model that reads tends to complete a calculation, or to correct it.</summary>
    [Theory]
    [InlineData("3 + 1/4 = 12/4 + 1/4 = 13/4", "3 + 1/4 = 13/4", "3 + 1/4 = 12/4? +? 1/4? =? 13/4")]
    [InlineData("3 + 1/4 =", "3 + 1/4 = 13/4", "3 + 1/4 = 13/4?")]
    [InlineData("1/4 = 13/4", "3 + 1/4 = 13/4", "3? +? 1/4 = 13/4")]
    [InlineData("2 1/5", "2 + 1/5", "2 +? 1/5")]
    [InlineData("8 - 3 = 5", "8 + 3 = 5", "8 -?+ 3 = 5")]
    public void PartSeenByOneReader_IsKeptAndDoubtful(string main, string second, string expected) => Assert.Equal(expected, Show([Question("", main)], second));

    [Fact]
    public void QuestionsSideBySide_AreFound_WhateverTheOrder() =>
        Assert.Equal(
            "a) 12/4 = 3|b) 10/5 = 2?7|c) 9/2 = 4 u + 1/2|d) 7/3 = 2 u + 1/3",
            Show(
                [Question("a", "12/4 = 3"), Question("b", "10/5 = 2"), Question("c", "9/2 = 4 u + 1/2"), Question("d", "7/3 = 2 u + 1/3")],
                "a 12/4 = 3 c 9/2 = 4 u + 1/2",
                "b 10/5 = 7 d 7/3 = 2 u + 1/3"));

    [Theory]
    [InlineData("7/3 = 2 10/5 = 7")]
    [InlineData("10/5 = 7 7/3 = 2")]
    public void CalculationsThatLookAlike_AreToldApartByTheirStart(string second) =>
        Assert.Equal("10/5 = 2?7|7/3 = 2", Show([Question("", "10/5 = 2"), Question("", "7/3 = 2")], second));

    [Fact]
    public void MisreadQuestion_IsNotComparedWithItsNeighbour() =>
        Assert.Equal(
            "a) 9/5 = 9 x 1/5 = 5/5 + 1/5|b) 8/5?11/5 = 8?11 x 1/5 = 5/5 + 1/5",
            Show([Question("a", "9/5 = 9 x 1/5 = 5/5 + 1/5"), Question("b", "8/5 = 8 x 1/5 = 5/5 + 1/5")], "9/5 = 9 x 1/5 = 5/5 + 1/5", "11/5 = 11 x 1/5 = 5/5 + 1/5"));

    [Fact]
    public void LineReadTwiceByTheMainReader_IsDoubtful() =>
        Assert.Equal("a) 6 + 1 = 7|b) 6? +? 1? =? 7?", Show([Question("a", "6 + 1 = 7"), Question("b", "6 + 1 = 7")], "6 + 1 = 7"));

    [Fact]
    public void LineThatTheSecondReaderMissed_IsDoubtful_WithoutAnotherReading() =>
        Assert.Equal("a) 12/4 = 3|b) 25? -? 8? =? 17?", Show([Question("a", "12/4 = 3"), Question("b", "25 - 8 = 17")], "a 12/4 = 3"));

    [Fact]
    public void CalculationThatTheMainReaderMissed_IsAdded_WhereItWasSeen() =>
        Assert.Equal(
            "a) 12/4 = 3|25? -? 8? =? 17?|c) 6 x 7 = 42",
            Show([Question("a", "12/4 = 3"), Question("c", "6 x 7 = 42")], "a 12/4 = 3", "b 25 - 8 = 17", "c 6 x 7 = 42"));

    [Fact]
    public void ScoresOfTheTeacher_AreLeftOut() =>
        Assert.Equal("a) 12/4 = 3", Show([Question("a", "12/4 = 3")], "9/10", "a 12/4 = 3 X", "+ 1 pour le soin"));

    [Fact]
    public void WhatIsAroundTheQuestions_IsSetAside()
    {
        var line = Assert.Single(MathsComparison.Compare([new("", "ex : 8/4 = 2", false)], [Parts("ex 8/4 = 3")]));
        Assert.All(line, w => Assert.True(w.IsSetAside));
    }

    [Fact]
    public void AnswerOnSeveralLines_ShowsItsLabelOnce() =>
        Assert.Equal("a) 3 + 4|= 7|b) 5 = 5", Show([Question("a", "3 + 4"), Question("a", "= 7"), Question("b", "5 = 5")], "3 + 4", "= 7", "5 = 5"));

    /// <summary>Every number of a line was once highlighted with the whole line, somewhere else on the page.</summary>
    [Fact]
    public void Part_IsWhereTheSecondReaderSawIt()
    {
        WordPlace three = new(0.1, 0.2, 0.05, 0.05), two = new(0.3, 0.2, 0.05, 0.05);
        var line = Assert.Single(MathsComparison.Compare([new("a", "3 = 5", true)], [[new("3", three), new("2", two)]]));
        Assert.Equal([("a)", null), ("3", three), ("=", null), ("5", two)], line.Select(w => (w.Text, w.Place)));
    }

    /// <summary>Mistral OCR once added a hundred lines to a page that had ten.</summary>
    [Fact]
    public void LinesMadeUpByAReaderInALoop_AreLeftOut()
    {
        string[] loop = [.. Enumerable.Range(1, 40).Select(i => $"{99 - i} x 1/5 = {99 - i}/5")];
        Assert.Equal("a) 7 x 1/5 = 7/5|b) 3 + 4 = 7", Show([Question("a", "7 x 1/5 = 7/5"), Question("b", "3 + 4 = 7")], ["7 x 1/5 = 7/5", .. loop, "3 + 4 = 7"]));
    }

    [Fact]
    public void TimesTable_IsNoLoop()
    {
        string[] table = [.. Enumerable.Range(1, 12).Select(i => $"{i} x 5 = {i * 5}")];
        Assert.Equal($"a) {string.Join('|', table)}", Show([.. table.Select(line => Question("a", line))], table));
    }

    [Fact]
    public void EmptyPage_HasNoLine() => Assert.Empty(MathsComparison.Compare([], []));

    private static MathsLine Question(string label, string text) => new(label, text, true);

    private static List<SeenWord> Parts(string line) => [.. MathsText.Split(line).Select(part => new SeenWord(part))];

    /// <summary>The lines, with a "?" after each doubtful part, then what the second reader saw instead.</summary>
    private static string Show(IReadOnlyList<MathsLine> main, params string[] second) =>
        string.Join('|', MathsComparison.Compare(main, [.. second.Select(Parts)]).Select(line => string.Join(' ', line.Select(w => w.IsDoubtful ? $"{w.Text}?{w.Alternative}" : w.Text))));
}
