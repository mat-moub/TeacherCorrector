namespace TeacherCorrector.Api.Reading;

/// <summary>A character seen on a photo. In maths it is only trusted for its place: a 1 may be read as a 7.</summary>
public sealed record SeenMark(char Character, WordPlace Place)
{
    /// <summary>What it costs to leave out a mark, or a character that should have one.</summary>
    public const double SkippedCost = 1;

    /// <summary>A dot or a stroke on paper: too often missed, or seen where there is none.</summary>
    private const string Ignored = "./,;*'’";

    /// <summary>The width of an ignored character, compared to the others.</summary>
    private const double IgnoredWidth = 0.3;

    private enum Kind
    {
        Digit,
        Sign,
        Letter
    }

    public bool IsLetter => KindOf(Character) == Kind.Letter;

    public double Middle => Place.Left + (Place.Width / 2);

    /// <summary>The marks of some words that stand on a part of the photo.</summary>
    public static List<SeenMark> On(WordPlace part, IEnumerable<SeenWord> words) => [.. words.SelectMany(Cut).Where(mark => mark.IsOn(part))];

    /// <summary>The frame around some marks.</summary>
    public static WordPlace Around(IEnumerable<SeenMark> marks) => marks.Select(mark => mark.Place).Aggregate((all, place) => all.Union(place));

    /// <summary>The characters of a text that are looked for on the photo.</summary>
    public static List<char> Characters(string text) => [.. text.Where(character => !Ignored.Contains(character)).Select(Simplify)];

    /// <summary>What separates some characters from some marks, whatever their order.</summary>
    /// <param name="characters">The characters looked for.</param>
    /// <param name="marks">What was seen.</param>
    /// <param name="misreadCost">What it costs to take a digit for another one, or a sign for another one, instead of leaving both out.</param>
    public static double Difference(IEnumerable<char> characters, IEnumerable<SeenMark> marks, double misreadCost)
    {
        List<char> missing = [.. characters], others = [];
        foreach (var mark in marks)
        {
            if (!missing.Remove(mark.Character)) others.Add(mark.Character);
        }

        var misread = 0;
        foreach (var other in others)
        {
            var match = missing.FindIndex(character => KindOf(character) == KindOf(other));
            if (match < 0) continue;
            missing.RemoveAt(match);
            misread++;
        }

        return (misread * misreadCost) + ((missing.Count + others.Count - misread) * SkippedCost);
    }

    private static IEnumerable<SeenMark> Cut(SeenWord word)
    {
        if (word.Place is not { } place) return [];
        var width = place.Width / word.Text.Sum(WidthOf);
        return word.Text.Select((character, i) => new SeenMark(Simplify(character), place with { Left = place.Left + (word.Text.Take(i).Sum(WidthOf) * width), Width = WidthOf(character) * width }))
            .Where(mark => !Ignored.Contains(mark.Character));
    }

    private static double WidthOf(char character) => Ignored.Contains(character) ? IgnoredWidth : 1;

    private bool IsOn(WordPlace part)
    {
        var y = Place.Top + (Place.Height / 2);
        return Middle >= part.Left && Middle <= part.Left + part.Width && y >= part.Top && y <= part.Top + part.Height;
    }

    private static char Simplify(char character) => character == '×' ? 'x' : char.ToLowerInvariant(character);

    private static Kind KindOf(char character)
    {
        if (char.IsAsciiDigit(character)) return Kind.Digit;
        return char.IsLetter(character) && character != 'x' ? Kind.Letter : Kind.Sign;
    }
}
