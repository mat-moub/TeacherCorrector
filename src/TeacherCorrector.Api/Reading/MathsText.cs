using System.Text.RegularExpressions;

namespace TeacherCorrector.Api.Reading;

/// <summary>Cuts a line of maths into numbers, signs and words. A fraction is a single number, written 13/6.</summary>
public static partial class MathsText
{
    /// <summary>The letter that stands for the multiplication sign.</summary>
    private const string Times = "x";

    /// <summary>Without the colon, which also ends an instruction.</summary>
    private static readonly string[] CalculationSigns = ["=", "+", "-", Times];

    /// <param name="line">Plain text, or the Markdown and LaTeX of Mistral OCR.</param>
    public static IReadOnlyList<string> Split(string line) => [.. Parts().Matches(Simplify(line)).Select(m => Spaces().Replace(m.Value, ""))];

    public static bool IsNumber(string part) => char.IsAsciiDigit(part[0]);

    /// <summary>A capital "X" is a word: teachers cross out a wrong answer with it.</summary>
    public static bool IsSign(string part) => part == Times || !char.IsLetterOrDigit(part[0]);

    /// <summary>Whether two parts say the same thing, however they are typed.</summary>
    public static bool IsSame(string part, string other) => string.Equals(part.Replace('.', ','), other.Replace('.', ','), StringComparison.OrdinalIgnoreCase);

    /// <summary>Whether a line computes something, unlike a date or an instruction.</summary>
    public static bool IsCalculation(string line)
    {
        var parts = Split(line);
        return parts.Count(IsNumber) > 1 && parts.Any(CalculationSigns.Contains);
    }

    /// <summary>One way to write what differs only by the reader.</summary>
    private static string Simplify(string line)
    {
        var text = LatexText().Replace(line, " ${text} ");

        // From the inside out: a fraction may hold another one.
        while (LatexFraction().IsMatch(text)) text = LatexFraction().Replace(text, " ${top}/${bottom} ");
        text = text.Replace("\\times", Times).Replace("\\cdot", Times).Replace("\\div", ":").Replace("\\%", "%");
        return LatexCommand().Replace(text, " ").Replace('×', 'x').Replace('÷', ':').Replace('−', '-').Replace('–', '-');
    }

    [GeneratedRegex(@"\d+(?:[.,]\d+)?(?:\s*/\s*\d+(?:[.,]\d+)?)?|\p{L}+(?:['’-]\p{L}+)*|[-+=<>≤≥≠≈:()%€°²³]", RegexOptions.CultureInvariant)]
    private static partial Regex Parts();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();

    [GeneratedRegex(@"\\(?:text|mathrm|mathbf)\s*\{(?<text>[^{}]*)\}")]
    private static partial Regex LatexText();

    [GeneratedRegex(@"\\[dt]?frac\s*\{(?<top>[^{}]*)\}\s*\{(?<bottom>[^{}]*)\}")]
    private static partial Regex LatexFraction();

    [GeneratedRegex(@"\\(?:begin|end)\{[^{}]*\}(?:\{[^{}]*\})?|\\[a-zA-Z]+")]
    private static partial Regex LatexCommand();
}
