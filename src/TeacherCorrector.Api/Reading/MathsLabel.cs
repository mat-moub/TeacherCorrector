using System.Text.RegularExpressions;

namespace TeacherCorrector.Api.Reading;

/// <summary>The label of a question, shown before what was read of it: "2a)".</summary>
public static partial class MathsLabel
{
    public static string Format(string label) => $"{label})";

    /// <summary>The letters and digits of a label, however it is written: "2. A)" is 2a.</summary>
    public static string Normalize(string label) => string.Concat(label.Where(char.IsLetterOrDigit)).ToLowerInvariant();

    /// <summary>Takes the label off a line. Null when it has none.</summary>
    public static (string? Label, string Text) Take(string line)
    {
        var match = Start().Match(line);
        return match.Success ? (Normalize(match.Groups["label"].Value), line[match.Length..]) : (null, line);
    }

    [GeneratedRegex(@"^\s*(?<label>[\p{L}\d]{1,5})\)\s*")]
    private static partial Regex Start();
}
