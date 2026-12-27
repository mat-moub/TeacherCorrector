using System.Globalization;
using System.Numerics;

namespace TeacherCorrector.Api.Grading;

/// <summary>Writes the result of a calculation the way a pupil is expected to: 3 + 1/4 is 13/4, and 17/5 may be 3 + 2/5.</summary>
public static class AnswerForm
{
    /// <summary>Whether a result is written as whole units and a fraction: "3 u + 2/5".</summary>
    public static bool IsDecomposed(MathsExpression side) => side.Parts is [var units, "+", var rest] && !IsFraction(units) && IsFraction(rest);

    /// <summary>Null when the result, or the way to write it, is not certain.</summary>
    /// <param name="isDecomposed">Whether the exercise asks for units and a fraction.</param>
    public static string? Write(MathsExpression statement, bool isDecomposed)
    {
        if (statement.Value is not { } value || value.Top.Sign < 0) return null;
        if (value.Bottom.IsOne) return Text(value.Top);
        if (statement.Parts.Any(IsDecimal)) return WriteDecimal(value);

        // 7 : 2 is 3,5 as well as 3 with 1 left.
        if (!statement.Parts.Any(IsFraction)) return null;
        var forms = isDecomposed ? new[] { Decompose(value, statement), WriteFraction(value, statement) } : [WriteFraction(value, statement)];
        return forms.FirstOrDefault(form => !MathsExpression.Parse(form).IsWrittenAs(statement));
    }

    private static string Decompose(Fraction value, MathsExpression statement)
    {
        var units = BigInteger.DivRem(value.Top, value.Bottom, out var rest);
        var fraction = WriteFraction(Fraction.Of(rest, value.Bottom), statement);
        return units.IsZero ? fraction : $"{Text(units)} + {fraction}";
    }

    /// <summary>Over the denominator of the calculation: 1/4 + 1/4 is 2/4, which a pupil is not always asked to simplify.</summary>
    private static string WriteFraction(Fraction value, MathsExpression statement)
    {
        var bottom = statement.Parts.Where(IsFraction).Select(p => BigInteger.Parse(p.Split('/')[1], NumberStyles.None, CultureInfo.InvariantCulture))
            .Aggregate(BigInteger.One, (common, next) => common / BigInteger.GreatestCommonDivisor(common, next) * next);
        var scale = BigInteger.Remainder(bottom, value.Bottom).IsZero ? bottom / value.Bottom : BigInteger.One;
        return $"{Text(value.Top * scale)}/{Text(value.Bottom * scale)}";
    }

    /// <summary>Null when the decimals never end.</summary>
    private static string? WriteDecimal(Fraction value)
    {
        const int MaxDecimals = 6;
        for (var decimals = 1; decimals <= MaxDecimals; decimals++)
        {
            var units = BigInteger.DivRem(value.Top * BigInteger.Pow(10, decimals), value.Bottom, out var rest);
            if (rest.IsZero) return Text(units).PadLeft(decimals + 1, '0').Insert(Math.Max(1, Text(units).Length - decimals), ",");
        }

        return null;
    }

    private static bool IsFraction(string part) => part.Contains('/', StringComparison.Ordinal);

    private static bool IsDecimal(string part) => part.AsSpan().ContainsAny(',', '.');

    private static string Text(BigInteger number) => number.ToString(CultureInfo.InvariantCulture);
}
