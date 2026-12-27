using TeacherCorrector.Api.Reading;

namespace TeacherCorrector.Api.Tests;

/// <summary>Where the numbers of a page of maths are, from the words seen on made-up photos.</summary>
public sealed class MathsPlacesTests
{
    private static readonly WordPlace Line = new(0.1, 0.2, 0.7, 0.1);

    [Fact]
    public void Fraction_IsFramedAlone_WithItsTwoNumbers()
    {
        var places = Find("1 + 3/6 = 9/6", Seen("1", 0.1, 0.2), Seen("+", 0.2, 0.22), Seen("3", 0.4, 0.2), Seen("6", 0.41, 0.26), Seen("=", 0.5, 0.22), Seen("9", 0.7, 0.2), Seen("6", 0.7, 0.26));
        Assert.Equal(new(0.1, 0.2, 0.02, 0.04), places[0]);
        Assert.Equal(new(0.4, 0.2, 0.03, 0.1), places[2]);
        Assert.Equal(new(0.7, 0.2, 0.02, 0.1), places[4]);
    }

    [Fact]
    public void CharactersSeenAsOneWord_AreToldApart()
    {
        var places = Find("7 x 2", new SeenWord("7x2", new(0.1, 0.2, 0.3, 0.04)));
        Assert.Equal([0.1, 0.2, 0.3], places.Select(p => p.Left));
    }

    [Fact]
    public void MisreadDigit_StillTellsThePlace() =>
        Assert.Equal(new(0.6, 0.2, 0.02, 0.04), Find("3 + 1", Seen("3", 0.1, 0.2), Seen("+", 0.35, 0.2), Seen("7", 0.6, 0.2))[2]);

    [Fact]
    public void FractionSeenByHalf_TakesTheHeightOfTheLine() =>
        Assert.Equal(new(0.4, 0.2, 0.02, 0.1), Find("1/2", Seen("2", 0.4, 0.26))[0]);

    [Fact]
    public void PartNotSeen_StandsBetweenItsNeighbours()
    {
        var place = Find("3 + 4", Seen("3", 0.1, 0.2), Seen("4", 0.7, 0.2))[1];
        Assert.Equal((0.12, 0.58), (place.Left, place.Width));
    }

    [Fact]
    public void WordsOfAnotherLine_AreLeftOut() =>
        Assert.Equal(0.1, Find("3", Seen("3", 0.4, 0.5))[0].Left);

    /// <summary>On a page photographed sideways, nothing tells which way the line goes.</summary>
    [Fact]
    public void LineThatGoesDownThePhoto_IsFramedWhole()
    {
        WordPlace line = new(0.1, 0.1, 0.05, 0.6);
        Assert.All(MathsPartPlaces.Find(["3", "=", "3"], new(line, [])), place => Assert.Equal(line, place));
    }

    /// <summary>Mistral OCR sometimes gives the whole page as a single block.</summary>
    [Fact]
    public void LinesOfOneBlock_AreFoundInOrder()
    {
        var lines = MathsLinePlaces.Find(
            ["1+3/6=9/6", "2+1/4=9/4"],
            WordPlace.WholePhoto,
            [[Seen("1+3=9", 0.1, 0.2)], [Seen("6", 0.12, 0.26), Seen("6", 0.2, 0.26)], [Seen("2+1=9", 0.1, 0.4)], [Seen("4", 0.12, 0.46), Seen("4", 0.2, 0.46)]]);
        Assert.Equal([(0.2, 0.1), (0.4, 0.1)], lines.Select(l => (l!.Place.Top, l.Place.Height)));
    }

    [Fact]
    public void LineThatWasNotSeen_HasNoPlace_RatherThanTheOneOfAnother()
    {
        var lines = MathsLinePlaces.Find(["1+3/6=9/6", "2+1/4=9/4"], WordPlace.WholePhoto, [[Seen("1+3=9", 0.1, 0.2)], [Seen("6", 0.12, 0.26), Seen("6", 0.2, 0.26)], [Seen("Consigne:7", 0.1, 0.6)]]);
        Assert.Equal([false, true], lines.Select(l => l is null));
    }

    [Fact]
    public void OnlyLineOfAPage_IsNotTheWholePhoto() =>
        Assert.Equal(new(0.1, 0.2, 0.06, 0.04), MathsLinePlaces.Find(["3+4"], WordPlace.WholePhoto, [[Seen("3+4", 0.1, 0.2)]])[0]!.Place);

    [Fact]
    public void Punctuation_StandsInTheFrameOfTheWordItJoins()
    {
        UprightWord Word(string text, double left) => new(Seen(text, left, 0.2), left, left + 0.02, 0.22, 0.04);
        var word = Assert.Single(Assert.Single(LineAssembler.Assemble([Word("7", 0.1), Word(".", 0.12)])));
        Assert.Equal(new("7.", new(0.1, 0.2, 0.04, 0.04)), word);
    }

    private static IReadOnlyList<WordPlace> Find(string line, params SeenWord[] words) => MathsPartPlaces.Find(MathsText.Split(line), MathsLinePlaces.Find([line], Line, [words])[0]!);

    /// <summary>A word whose characters are 0.02 wide and 0.04 high.</summary>
    private static SeenWord Seen(string text, double left, double top) => new(text, new(left, top, Math.Round(text.Length * 0.02, 4), 0.04));
}
