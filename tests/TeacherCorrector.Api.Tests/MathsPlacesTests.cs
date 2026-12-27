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

    /// <summary>The teacher's ticks take room on the paper, and two fractions were read as a single word.</summary>
    [Fact]
    public void QuestionsOfOneRow_AreFollowedFromTheNumbersThatAreSure()
    {
        SeenWord Wide(string text, double left, double right) => new(text, new(left, 0.2, right - left, 0.04));
        var line = MathsLinePlaces.Find(["a3+1/8=52/8b3+3/7=53/7c6+1/3=4/3"], new(0.23, 0.2, 0.61, 0.1), [[
            Wide("1.", 0.24, 0.246), Wide("3", 0.253, 0.271), Wide("+", 0.281, 0.312), Wide("3", 0.322, 0.33), Wide("-52", 0.336, 0.402),
            Wide("b.", 0.414, 0.439), Wide("3", 0.448, 0.459), Wide("+", 0.47, 0.488), Wide("3-3", 0.497, 0.558), Wide("V*c.", 0.567, 0.632),
            Wide("6", 0.643, 0.656), Wide("+", 0.665, 0.691), Wide("3", 0.7, 0.718), Wide("=4", 0.728, 0.775), Wide("V", 0.784, 0.81)]])[0]!;
        var places = MathsPartPlaces.Find(MathsText.Split("a 3+1/8=52/8 b 3+3/7=53/7 c 6+1/3=4/3"), line);
        Assert.InRange(places[11].Left, 0.53, 0.55);
    }

    [Fact]
    public void TickAfterANumber_IsNotFramedWithIt() =>
        Assert.Equal(new(0.6, 0.2, 0.04, 0.04), Find("3 x 9 = 27", Seen("3", 0.1, 0.2), Seen("x", 0.2, 0.2), Seen("9", 0.3, 0.2), Seen("=", 0.45, 0.2), Seen("27", 0.6, 0.2), Seen("V", 0.66, 0.2))[4]);

    [Fact]
    public void Dot_TakesLessRoomThanTheDigitItFollows() =>
        Assert.InRange(Find("6", Seen("6.", 0.1, 0.2))[0].Width, 0.03, 0.035);

    /// <summary>A narrow frame is closer to the number than the one that the whole line lets expect, over the sign.</summary>
    [Fact]
    public void FirstNumberNotSeen_StandsBeforeTheSignThatFollowsIt()
    {
        var place = Find("1 + 3 = 4", Seen("+", 0.16, 0.2), Seen("3", 0.4, 0.2), Seen("=", 0.55, 0.2), Seen("4", 0.7, 0.2))[0];
        Assert.Equal((0.1, 0.06), (place.Left, place.Width));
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

    /// <summary>A handwritten line of which the other reader only saw a few numbers.</summary>
    [Fact]
    public void LineHardlySeen_InABlockWithAPlace_IsFoundByItsHeight()
    {
        var lines = MathsLinePlaces.Find(["1+3/6=6/6+3/6=9/6", "2+1/4=8/4+1/4=9/4"], new(0.1, 0.2, 0.6, 0.2), [[Seen("+3=6+3=", 0.16, 0.22)], [Seen("7", 0.14, 0.32), Seen("4", 0.5, 0.32)]]);
        Assert.Equal([new(0.1, 0.22, 0.2, 0.04), new(0.1, 0.32, 0.42, 0.04)], lines.Select(l => l!.Place));
    }

    [Fact]
    public void LineNotSeen_InABlockWithAPlace_TakesItsShareOfTheHeight()
    {
        var lines = MathsLinePlaces.Find(["3+4", "5+2"], new(0.1, 0.2, 0.6, 0.2), [[Seen("3+4", 0.1, 0.22)]]);
        Assert.Equal(new(0.1, 0.3, 0.6, 0.1), lines[1]!.Place);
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
