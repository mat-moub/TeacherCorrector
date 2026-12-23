using System.Text;
using System.Text.RegularExpressions;

namespace TeacherCorrector.Api.Grading;

/// <summary>Cuts a text into words and punctuation marks, the way teachers count: "s'installe" makes two words, "d'abord" a single one.</summary>
public static partial class DictationText
{
    public static IReadOnlyList<string> Split(string text) => [.. Parts().Matches(Normalize(text)).Select(m => m.Value)];

    public static int CountWords(string text) => Split(text).Count(part => !IsMark(part));

    public static bool IsMark(string part) => !char.IsLetterOrDigit(part[0]);

    /// <summary>Whether the last word of a line goes on with the first one of the next line.</summary>
    public static bool IsCutAtLineEnd(string word) => LineCut().IsMatch(word.Normalize(NormalizationForm.FormC) + "\n");

    /// <summary>One way to write what differs only by the keyboard, the pen or a cut at the end of a line.</summary>
    private static string Normalize(string text) =>
        LineCut().Replace(text.Normalize(NormalizationForm.FormC), "").Replace('’', '\'').Replace('‘', '\'')
            .Replace("œ", "oe").Replace("Œ", "Oe").Replace("...", "…");

    [GeneratedRegex(@"aujourd'hui|\bd'abord\b|[\p{L}\p{Nd}]+(?:-[\p{L}\p{Nd}]+)*'?|[.,;:!?…]", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Parts();

    [GeneratedRegex(@"(?<=\p{L})-[ \t]*\r?\n\s*")]
    private static partial Regex LineCut();
}
