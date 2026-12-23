using TeacherCorrector.Api.Reading;

namespace TeacherCorrector.Api.Tests;

/// <summary>The rules that turn two raw readings into lines of words, some of them doubtful.</summary>
public sealed class ReadingRulesTests
{
    [Fact]
    public void Lines_ThatSlant_StayInOnePiece()
    {
        // Each word sits 12 higher than the one on its left: at the end, the line has climbed above the start of the first one.
        var words = Enumerable.Range(0, 6).SelectMany(i => new[] { Word($"a{i}", i, 100 - (12 * i)), Word($"b{i}", i, 160 - (12 * i)) }).Reverse().ToList();
        Assert.Equal(["a0 a1 a2 a3 a4 a5", "b0 b1 b2 b3 b4 b5"], LineAssembler.Assemble(words).Select(l => string.Join(' ', l.Select(w => w.Text))));
    }

    [Fact]
    public void Punctuation_ReadAlone_JoinsTheWordBefore() =>
        Assert.Equal(["Le", "chat,", "dort."], Assert.Single(LineAssembler.Assemble([Word("Le", 0, 50), Word("chat", 1, 50), Word(",", 2, 50), Word("dort", 3, 50), Word(".", 4, 50)])).Select(w => w.Text));

    [Fact]
    public void Page_WithoutWords_HasNoLine()
    {
        Assert.Empty(LineAssembler.Assemble([]));
        Assert.Empty(ReadingComparison.Compare([], []));
    }

    [Theory]
    [InlineData("jardain", "jardin")]
    [InlineData("a", "à")]
    [InlineData("le", "Le")]
    public void Words_WithOtherLetters_AreDoubtful(string main, string second) =>
        Assert.Equal(new ReadWord(main, second, true), Only(main, second));

    [Theory]
    [InlineData("dort.", "dort")]
    [InlineData("l'arbre", "l’arbre,")]
    public void Words_WithTheSameLetters_AreTrusted(string main, string second) =>
        Assert.Equal(new ReadWord(main, null, false), Only(main, second));

    [Fact]
    public void Words_SeenByOneReader_AreKeptAndDoubtful()
    {
        var lines = ReadingComparison.Compare([Line("Le chat xx"), Line("dort")], [Line("Le petit chat"), Line("dort")]);
        Assert.Equal(["Le", "petit?", "chat", "xx?"], lines[0].Select(w => w.IsDoubtful ? w.Text + "?" : w.Text));
        Assert.Equal(new ReadWord("dort", null, false), Assert.Single(lines[1]));
    }

    [Theory]
    [InlineData("il part a Lille.|Pour jouer dehors", "il part a Lille.|Pour? jouer dehors")]
    [InlineData("il part a Lille. demain|jouer dehors", "il part a Lille. demain?|jouer dehors")]
    [InlineData("il part a Lille. demain|Pour jouer dehors", "il part a Lille. demain?|Pour? jouer dehors")]
    public void MissedWord_BetweenTwoLines_GoesToTheLineOfTheSecondReader(string second, string expected) =>
        Assert.Equal(expected, Show(ReadingComparison.Compare([Line("il part a Lille."), Line("jouer dehors")], [.. second.Split('|').Select(Line)])));

    [Theory]
    [InlineData(0.34, "Il court|il part a|Pour? jouer dehors")]
    [InlineData(0.21, "Il court|il part a Pour?|jouer dehors")]
    public void MissedWord_WhenTheSecondReaderJoinsTheLines_GoesToTheHoleAtTheMargin(double nextLineLeft, string expected)
    {
        IReadOnlyList<IReadOnlyList<SeenWord>> main =
        [
            [Placed("Il", 0.2, 0.1), Placed("court", 0.4, 0.1)],
            [Placed("il", 0.21, 0.2), Placed("part", 0.4, 0.2), Placed("a", 0.8, 0.2)],
            [Placed("jouer", nextLineLeft, 0.3), Placed("dehors", 0.6, 0.3)],
        ];
        Assert.Equal(expected, Show(ReadingComparison.Compare(main, [Line("Il court il part a Pour jouer dehors")])));
    }

    /// <summary>The teacher's marks under a line make a line of their own, that the second reader seldom sees.</summary>
    [Theory]
    [InlineData("il part a|Pour jouer dehors", "il part a|A? O?|Pour? jouer dehors")]
    [InlineData("il part a|A O|Pour jouer dehors", "il part a|A O|Pour? jouer dehors")]
    [InlineData("il part a|Pour|jouer dehors", "il part a|A? O?|Pour? jouer dehors")]
    [InlineData("il part a Pour jouer dehors", "il part a|A? O?|Pour? jouer dehors")]
    [InlineData("il part a demain|jouer dehors", "il part a demain?|A? O?|jouer dehors")]
    public void MissedWord_BesideTheTeachersMarks_GoesToTheLineOfThePupil(string second, string expected)
    {
        IReadOnlyList<IReadOnlyList<SeenWord>> main =
        [
            [Placed("il", 0.21, 0.2), Placed("part", 0.4, 0.2), Placed("a", 0.8, 0.2)],
            [Placed("A", 0.22, 0.25), Placed("O", 0.5, 0.25)],
            [Placed("jouer", 0.34, 0.3), Placed("dehors", 0.6, 0.3)],
        ];
        Assert.Equal(expected, Show(ReadingComparison.Compare(main, [.. second.Split('|').Select(Line)])));
    }

    [Fact]
    public void MissedWord_AmongManyMarks_StillGoesToTheHoleAtTheMargin()
    {
        // More lines are made of marks, far to the right, than of the pupil's text.
        IReadOnlyList<IReadOnlyList<SeenWord>> main =
        [
            [Placed("il", 0.21, 0.2), Placed("part", 0.3, 0.2), Placed("a", 0.45, 0.2), Placed("la", 0.5, 0.2), Placed("mer", 0.6, 0.2), Placed("demain", 0.7, 0.2)],
            [Placed("O", 0.5, 0.25)],
            [Placed("jouer", 0.34, 0.3), Placed("dehors", 0.6, 0.3)],
            [Placed("H", 0.6, 0.35)],
            [Placed("O", 0.7, 0.4)],
        ];
        Assert.Equal("il part a la mer demain|O?|Pour? jouer dehors|H?|O?", Show(ReadingComparison.Compare(main, [Line("il part a la mer demain Pour jouer dehors")])));
    }

    [Fact]
    public void MissedWord_OnAPageTakenSideways_StaysAfterTheWordBefore()
    {
        // The text runs down the photo: a place far from the left side says nothing about the start of the line.
        IReadOnlyList<IReadOnlyList<SeenWord>> main = [[Placed("il", 0.2, 0.1), Placed("part", 0.2, 0.8)], [Placed("jouer", 0.5, 0.1)]];
        Assert.Equal("il part Pour?|jouer", Show(ReadingComparison.Compare(main, [Line("il part Pour jouer")])));
    }

    [Fact]
    public void Words_KeepThePlaceGivenByTheMainReader()
    {
        var place = new WordPlace(0.1, 0.2, 0.3, 0.05);
        var line = Assert.Single(ReadingComparison.Compare([[new("Le", place), new("cha", place), new("xx", place)]], [Line("Le petit chat")]));
        Assert.Equal([place, null, place, place], line.Select(w => w.Place));
    }

    /// <summary>Saving a page again removes its grading when its text differs, even by a new empty field.</summary>
    [Fact]
    public void Words_WithoutAPlace_AreKeptAsBeforePlacesExisted() =>
        Assert.Equal("""[[{"Text":"Le","Alternative":null,"IsDoubtful":false,"IsSetAside":false}]]""", ReadingText.Format([[new ReadWord("Le", null, false)]]));

    [Theory]
    [InlineData("chien", "Zoé|Le chien?chat dort")]
    [InlineData("gros chat", "Zoé|Le gros chat dort")]
    [InlineData(" ", "Zoé|Le dort")]
    public void Word_Rewritten_LeavesTheOthersAlone(string text, string expected) => Assert.Equal(expected, Rewrite([2], text));

    [Theory]
    [InlineData("chat dormait", "Zoé|Le chat dormait?dort")]
    [InlineData("chaton", "Zoé|Le chaton")]
    public void SeveralWords_AreRewrittenOneForOne_OrTogether(string text, string expected) => Assert.Equal(expected, Rewrite([2, 3], text));

    /// <summary>Rewrites "Le chat dort", under a name set aside. Shows after "?" what each word replaced.</summary>
    private static string Rewrite(IReadOnlyList<int> numbers, string text)
    {
        var page = ReadingText.Format([[new ReadWord("Zoé", null, false, IsSetAside: true)], [new("Le", null, false), new("chat", null, false, WasDoubtful: true), new("dort", null, false)]]);
        var lines = ReadingText.Parse(ReadingText.Rewrite(page, numbers, text));
        Assert.All(lines.SelectMany(l => l).Where(w => w.Text.StartsWith("ch", StringComparison.Ordinal)), w => Assert.True(w.WasDoubtful));
        return string.Join('|', lines.Select(l => string.Join(' ', l.Select(w => w.Alternative is null ? w.Text : $"{w.Text}?{w.Alternative}"))));
    }

    private static string Show(IReadOnlyList<IReadOnlyList<ReadWord>> lines) =>
        string.Join('|', lines.Select(l => string.Join(' ', l.Select(w => w.IsDoubtful ? w.Text + "?" : w.Text))));

    /// <summary>A word whose letters are all 0.02 wide.</summary>
    private static SeenWord Placed(string text, double left, double top) => new(text, new(left, top, text.Length * 0.02, 0.05));

    private static ReadWord Only(string main, string second) => Assert.Single(Assert.Single(ReadingComparison.Compare([Line(main)], [Line(second)])));

    private static IReadOnlyList<SeenWord> Line(string words) => [.. words.Split(' ').Select(w => new SeenWord(w))];

    private static UprightWord Word(string text, int position, double y) => new(new(text), position * 100, (position * 100) + 80, y, 40);
}
