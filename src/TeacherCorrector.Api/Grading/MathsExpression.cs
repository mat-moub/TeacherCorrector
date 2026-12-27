using TeacherCorrector.Api.Reading;

namespace TeacherCorrector.Api.Grading;

/// <summary>One side of an equality, such as "3 + 1/4" or "3 u + 2/5". The words, units included, are left out.</summary>
public sealed class MathsExpression
{
    private static readonly Dictionary<string, string> SpokenSigns = new(StringComparer.OrdinalIgnoreCase) { ["plus"] = "+", ["moins"] = "-", ["fois"] = "x" };

    /// <param name="parts">Cut by <see cref="MathsText.Split"/>.</param>
    public MathsExpression(IEnumerable<string> parts)
    {
        var kept = new List<string>();
        foreach (var part in parts.Select(p => SpokenSigns.GetValueOrDefault(p, p)))
        {
            if (!MathsText.IsNumber(part) && !MathsText.IsSign(part))
            {
                HasWords = true;
                continue;
            }

            // "2 1/4" is 2 + 1/4, unless another operation comes first.
            if (IsFraction(part) && kept.Count > 0 && IsWhole(kept[^1]) && (kept.Count == 1 || kept[^2] == "+")) kept.Add("+");
            kept.Add(part);
        }

        Parts = kept;
        Value = new Calculation(kept).Run();
    }

    /// <summary>The numbers and the signs.</summary>
    public IReadOnlyList<string> Parts { get; }

    /// <summary>Whether words were left out: they may change what is asked, as in "le double de 14".</summary>
    public bool HasWords { get; }

    /// <summary>Null when it is not a calculation that can be done, such as "7 reste 2".</summary>
    public Fraction? Value { get; }

    public bool IsEmpty => Parts.Count == 0;

    public static MathsExpression Parse(string text) => new(MathsText.Split(text));

    /// <summary>Whether two sides are written the same, and not only worth the same.</summary>
    public bool IsWrittenAs(MathsExpression other) => Parts.Count == other.Parts.Count && Parts.Zip(other.Parts).All(p => IsSamePart(p.First, p.Second));

    private static bool IsSamePart(string part, string other) =>
        MathsText.IsSame(part, other) || (MathsText.IsNumber(part) && MathsText.IsNumber(other) && !IsFraction(part) && !IsFraction(other) && Fraction.Parse(part) == Fraction.Parse(other));

    private static bool IsFraction(string part) => part.Contains('/', StringComparison.Ordinal);

    private static bool IsWhole(string part) => part.All(char.IsAsciiDigit);

    /// <summary>Computes in the usual order: parentheses, then products and divisions, then sums.</summary>
    private sealed class Calculation(IReadOnlyList<string> parts)
    {
        private int position;

        private string? Next => position < parts.Count ? parts[position] : null;

        public Fraction? Run() => Sum() is { } value && Next is null ? value : null;

        private Fraction? Sum()
        {
            var total = Product();
            while (total is not null && Next is "+" or "-")
            {
                var isAdded = parts[position++] == "+";
                var term = Product();
                total = isAdded ? total + term : total - term;
            }

            return total;
        }

        private Fraction? Product()
        {
            var total = Factor();
            while (total is not null && Next is "x" or ":")
            {
                var isMultiplied = parts[position++] == "x";
                total = Factor() is not { } factor ? null : isMultiplied ? total * factor : total.Value.DividedBy(factor);
            }

            return total;
        }

        private Fraction? Factor()
        {
            if (Next is not { } part) return null;
            position++;
            if (MathsText.IsNumber(part)) return Fraction.Parse(part);
            if (part != "(") return null;
            var inside = Sum();
            if (Next != ")") return null;
            position++;
            return inside;
        }
    }
}
