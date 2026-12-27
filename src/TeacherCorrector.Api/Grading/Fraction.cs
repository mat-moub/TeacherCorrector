using System.Globalization;
using System.Numerics;

namespace TeacherCorrector.Api.Grading;

/// <summary>An exact number: 1/3 + 1/3 + 1/3 is 1, which decimals would miss.</summary>
public readonly record struct Fraction
{
    private Fraction(BigInteger top, BigInteger bottom)
    {
        var divisor = BigInteger.GreatestCommonDivisor(top, bottom) * bottom.Sign;
        (Top, Bottom) = (top / divisor, bottom / divisor);
    }

    public BigInteger Top { get; }
    public BigInteger Bottom { get; }

    /// <param name="bottom">Not zero.</param>
    public static Fraction Of(BigInteger top, BigInteger bottom) => new(top, bottom);

    /// <summary>Reads "12", "3,5" or "13/6". Null for a division by zero.</summary>
    public static Fraction? Parse(string number)
    {
        var parts = number.Split('/');
        return parts.Length == 1 ? ParseDecimal(parts[0]) : ParseDecimal(parts[0]).DividedBy(ParseDecimal(parts[1]));
    }

    public static Fraction operator +(Fraction left, Fraction right) => new((left.Top * right.Bottom) + (right.Top * left.Bottom), left.Bottom * right.Bottom);

    public static Fraction operator -(Fraction left, Fraction right) => new((left.Top * right.Bottom) - (right.Top * left.Bottom), left.Bottom * right.Bottom);

    public static Fraction operator *(Fraction left, Fraction right) => new(left.Top * right.Top, left.Bottom * right.Bottom);

    /// <summary>Null for a division by zero.</summary>
    public Fraction? DividedBy(Fraction other) => other.Top.IsZero ? null : new(Top * other.Bottom, Bottom * other.Top);

    private static Fraction ParseDecimal(string number)
    {
        var parts = number.Replace(',', '.').Split('.');
        var decimals = parts.Length > 1 ? parts[1] : "";
        return new(BigInteger.Parse(parts[0] + decimals, NumberStyles.None, CultureInfo.InvariantCulture), BigInteger.Pow(10, decimals.Length));
    }
}
