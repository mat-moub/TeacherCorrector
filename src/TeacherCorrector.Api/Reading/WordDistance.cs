using System.Globalization;
using System.Text;

namespace TeacherCorrector.Api.Reading;

/// <summary>How far apart two words are, to find which word of one text answers which word of another.</summary>
public static class WordDistance
{
    /// <summary>Two words that differ only by an accent or a capital.</summary>
    private const double SameLettersCost = 0.2;

    /// <summary>Added to the above, two words with nothing in common cost more than skipping both: they are never paired.</summary>
    private const double DifferentLettersCost = 2;

    /// <summary>
    /// What has to be identical: every letter, accent and capital. Not the punctuation around the word: the readers
    /// rarely agree on it.
    /// </summary>
    public static string Letters(string word)
    {
        var text = word.Replace('’', '\'').Replace('‘', '\'');
        var start = 0;
        var end = text.Length;
        while (start < end && !char.IsLetterOrDigit(text[start])) start++;
        while (end > start && !char.IsLetterOrDigit(text[end - 1])) end--;
        return start == end ? text : text[start..end];
    }

    /// <summary>From 0 for the same letters to 2.2 for two words with nothing in common.</summary>
    public static double Cost(string main, string second)
    {
        if (main == second) return 0;
        var (from, to) = (Simplify(main), Simplify(second));
        return SameLettersCost + (DifferentLettersCost * Distance(from, to) / Math.Max(1, Math.Max(from.Length, to.Length)));
    }

    /// <summary>Without accents or capitals, so that "a" is compared to "à" rather than taken for another word.</summary>
    private static string Simplify(string word) =>
        string.Concat(word.Normalize(NormalizationForm.FormD).Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)).ToLowerInvariant();

    /// <summary>How many letters to add, remove or replace to go from one word to the other (Levenshtein).</summary>
    private static int Distance(string from, string to)
    {
        var previous = Enumerable.Range(0, to.Length + 1).ToArray();
        for (var i = 1; i <= from.Length; i++)
        {
            var current = new int[to.Length + 1];
            current[0] = i;
            for (var j = 1; j <= to.Length; j++)
                current[j] = Math.Min(Math.Min(current[j - 1], previous[j]) + 1, previous[j - 1] + (from[i - 1] == to[j - 1] ? 0 : 1));
            previous = current;
        }

        return previous[^1];
    }
}
