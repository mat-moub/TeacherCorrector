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
        Assert.Equal(["a0 a1 a2 a3 a4 a5", "b0 b1 b2 b3 b4 b5"], LineAssembler.Assemble(words).Select(l => string.Join(' ', l)));
    }

    [Fact]
    public void Punctuation_ReadAlone_JoinsTheWordBefore() =>
        Assert.Equal(["Le", "chat,", "dort."], Assert.Single(LineAssembler.Assemble([Word("Le", 0, 50), Word("chat", 1, 50), Word(",", 2, 50), Word("dort", 3, 50), Word(".", 4, 50)])));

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
        var lines = ReadingComparison.Compare([["Le", "chat", "xx"], ["dort"]], [["Le", "petit", "chat"], ["dort"]]);
        Assert.Equal(["Le", "petit?", "chat", "xx?"], lines[0].Select(w => w.IsDoubtful ? w.Text + "?" : w.Text));
        Assert.Equal(new ReadWord("dort", null, false), Assert.Single(lines[1]));
    }

    private static ReadWord Only(string main, string second) => Assert.Single(Assert.Single(ReadingComparison.Compare([[main]], [[second]])));

    private static PlacedWord Word(string text, int position, double y) => new(text, position * 100, (position * 100) + 80, y, 40);
}
