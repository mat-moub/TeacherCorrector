namespace TeacherCorrector.Api.Reading;

/// <summary>
/// Finds where each number and sign of a line of maths is on the photo. One reader understands the line but only tells
/// where it is as a whole; another places every word it sees, but loses the fractions and misses signs. The line is
/// followed from left to right on what the second one saw.
/// </summary>
public static class MathsPartPlaces
{
    /// <summary>What it costs to find a part one character away from where the line lets expect it, or one character too wide.</summary>
    private const double DistanceCost = 0.3;

    /// <summary>What it costs to take a digit or a sign for another one: they are often misread, and few stand where a part is expected.</summary>
    private const double MisreadCost = 0.5;

    /// <summary>The space around a part, compared to a character.</summary>
    private const double Space = 1;

    /// <summary>With less of the room they need between their neighbours, the parts that were not found are placed from the whole line.</summary>
    private const double MinShareOfRoom = 0.3;

    /// <summary>A line higher than this, compared to its width, goes up or down the photo: nothing tells which way.</summary>
    private const double MaxHeight = 2;

    /// <summary>The place of each part of a line, in order.</summary>
    /// <param name="parts">The line, as <see cref="MathsText"/> cuts it.</param>
    /// <param name="line">Where the line is, with what the other reader saw on it. Without any mark, the parts share the line by their length.</param>
    public static IReadOnlyList<WordPlace> Find(IReadOnlyList<string> parts, PlacedLine line)
    {
        var (place, marks) = line;
        if (place.Height > place.Width * MaxHeight) return [.. parts.Select(_ => place)];
        var usual = Share(parts, place, place.Left, Right(place));

        // A tick, or the space between two questions, pushes what follows it: the others are looked for between the parts that are sure.
        var expected = FillHoles(parts, place, usual, Follow(parts, usual, marks, isSure: true));
        return FillHoles(parts, place, expected, Follow(parts, expected, marks));
    }

    /// <summary>Shares some room of the line between parts, by their length.</summary>
    private static List<WordPlace> Share(IEnumerable<string> parts, WordPlace line, double left, double right)
    {
        var character = (right - left) / parts.Sum(Length);
        var places = new List<WordPlace>();
        foreach (var width in parts.Select(part => Length(part) * character))
        {
            places.Add(WordPlace.Around([(left, line.Top), (left + width, line.Top + line.Height)]));
            left += width;
        }

        return places;
    }

    /// <summary>How long a part is on paper, in characters. A fraction is as long as the longer of its two numbers.</summary>
    private static double Length(string part) => part.Split('/').Max(number => number.Length) + Space;

    private static double Right(WordPlace place) => place.Left + place.Width;

    /// <summary>Gives each part the marks in a row that look the most like it. Null for a part that has none, or that is misread when only those that are sure are wanted.</summary>
    private static WordPlace?[] Follow(IReadOnlyList<string> parts, List<WordPlace> expected, IReadOnlyList<SeenMark> marks, bool isSure = false)
    {
        List<List<char>> characters = [.. parts.Select(SeenMark.Characters)];
        var runs = RunAlignment.Find(
            [.. characters.Select(c => c.Count + 1)],
            [.. marks.Select(_ => SeenMark.SkippedCost)],
            (part, run) => SeenMark.Difference(characters[part], Take(run), MisreadCost) + DistanceFrom(expected[part], Length(parts[part]), Take(run)));
        return [.. runs.Select((run, part) => run.Count == 0 || (isSure && IsMisread(part, run)) ? null : Frame(characters[part].Count, expected[part], WithoutTick(parts[part], Take(run))))];

        bool IsMisread(int part, Run run) => SeenMark.Difference(characters[part], Take(run), MisreadCost) > 0;

        List<SeenMark> Take(Run run) => [.. marks.Skip(run.Start).Take(run.Count)];
    }

    private static double DistanceFrom(WordPlace expected, double length, List<SeenMark> marks)
    {
        if (marks.Count == 0) return 0;
        var frame = SeenMark.Around(marks);
        var distance = Math.Abs(frame.Left + (frame.Width / 2) - expected.Left - (expected.Width / 2)) + Math.Max(0, frame.Width - expected.Width);
        return DistanceCost * distance * length / expected.Width;
    }

    /// <summary>The teacher's tick after a number is seen as a letter V. A number seen as letters only keeps them.</summary>
    private static List<SeenMark> WithoutTick(string part, List<SeenMark> marks)
    {
        List<SeenMark> digits = [.. marks.Where(mark => !mark.IsLetter)];
        return MathsText.IsNumber(part) && digits.Count > 0 ? digits : marks;
    }

    /// <summary>The frame of the marks. When some of the part was not seen, such as the bottom of a fraction, it is as high as the line.</summary>
    private static WordPlace Frame(int characters, WordPlace line, List<SeenMark> marks)
    {
        var frame = SeenMark.Around(marks);
        return marks.Count >= characters ? frame : frame with { Top = line.Top, Height = line.Height };
    }

    /// <summary>Places the parts that were not found between those that were.</summary>
    private static List<WordPlace> FillHoles(IReadOnlyList<string> parts, WordPlace line, List<WordPlace> expected, WordPlace?[] found)
    {
        var places = new List<WordPlace>();
        while (places.Count < parts.Count)
        {
            var start = places.Count;
            if (found[start] is { } place)
            {
                places.Add(place);
                continue;
            }

            var next = Array.FindIndex(found, start, p => p is not null);
            var end = next < 0 ? parts.Count : next;
            var (left, right) = (start == 0 ? line.Left : Right(places[^1]), next < 0 ? Right(line) : found[next]!.Left);
            var usual = expected[start..end];
            places.AddRange(right - left < usual.Sum(p => p.Width) * MinShareOfRoom ? usual : Share(parts.Skip(start).Take(end - start), line, left, right));
        }

        return places;
    }
}
