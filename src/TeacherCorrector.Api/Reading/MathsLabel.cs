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

    /// <summary>The number in the name of an exercise: "Exercice 2" is 2. Null when it has none.</summary>
    public static string? ExerciseNumber(string? exercise) => Digits().Match(exercise ?? "") is { Success: true } digits ? digits.Value : null;

    /// <summary>Puts the number of its exercise before the letter of a question. A label that already has a number keeps it.</summary>
    public static string Complete(string label, string? exercise) => label is [var letter] && char.IsLetter(letter) ? exercise + label : label;

    [GeneratedRegex(@"[0-9]{1,2}")]
    private static partial Regex Digits();

    [GeneratedRegex(@"^\s*(?<label>[\p{L}\d]{1,5})\)\s*")]
    private static partial Regex Start();
}
