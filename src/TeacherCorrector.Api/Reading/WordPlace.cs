namespace TeacherCorrector.Api.Reading;

/// <summary>Where a word is on the photo as a browser shows it, in fractions of its width and height.</summary>
public sealed record WordPlace(double Left, double Top, double Width, double Height)
{
    /// <summary>Finer than a pixel on a phone's photo, without filling the database with decimals.</summary>
    private const int Decimals = 4;

    public static readonly WordPlace WholePhoto = new(0, 0, 1, 1);

    /// <summary>The frame around some points, which may stand slightly outside the photo.</summary>
    public static WordPlace Around(IReadOnlyCollection<(double X, double Y)> points)
    {
        var (left, right) = (Clamp(points.Min(p => p.X)), Clamp(points.Max(p => p.X)));
        var (top, bottom) = (Clamp(points.Min(p => p.Y)), Clamp(points.Max(p => p.Y)));
        return new(left, top, Math.Round(right - left, Decimals), Math.Round(bottom - top, Decimals));
    }

    /// <summary>The frame around both places.</summary>
    public WordPlace Union(WordPlace other) =>
        Around([(Left, Top), (Left + Width, Top + Height), (other.Left, other.Top), (other.Left + other.Width, other.Top + other.Height)]);

    /// <summary>The same place with a margin around it, inside the photo.</summary>
    public WordPlace Widen(double horizontal, double vertical) =>
        Around([(Left - horizontal, Top - vertical), (Left + Width + horizontal, Top + Height + vertical)]);

    /// <summary>The place on the whole photo, when this one is on a part of it alone.</summary>
    public WordPlace Inside(WordPlace part) => Around(
    [
        (part.Left + (Left * part.Width), part.Top + (Top * part.Height)),
        (part.Left + ((Left + Width) * part.Width), part.Top + ((Top + Height) * part.Height))
    ]);

    /// <summary>Whether the middle of the other place is in this one.</summary>
    public bool Holds(WordPlace other)
    {
        var (x, y) = (other.Left + (other.Width / 2), other.Top + (other.Height / 2));
        return x >= Left && x <= Left + Width && y >= Top && y <= Top + Height;
    }

    /// <summary>The same place once the photo is turned clockwise by some quarter turns.</summary>
    public WordPlace Turn(int quarterTurns)
    {
        var place = this;
        for (var turn = 0; turn < quarterTurns; turn++) place = Around([(1 - place.Top - place.Height, place.Left), (1 - place.Top, place.Left + place.Width)]);
        return place;
    }

    private static double Clamp(double value) => Math.Round(Math.Clamp(value, 0, 1), Decimals);
}
