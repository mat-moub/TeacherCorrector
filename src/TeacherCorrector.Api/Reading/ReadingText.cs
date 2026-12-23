using System.Text.Json;

namespace TeacherCorrector.Api.Reading;

/// <summary>The form in which the lines of a page are kept in the database.</summary>
public static class ReadingText
{
    public static string Format(IEnumerable<IEnumerable<ReadWord>> lines) => JsonSerializer.Serialize(lines);

    /// <summary>What the pupil wrote for the assignment, without the words set aside.</summary>
    public static string PupilText(IEnumerable<string> pages) =>
        string.Join('\n', pages.SelectMany(Parse).Select(line => string.Join(' ', line.Where(w => !w.IsSetAside).Select(w => w.Text))).Where(line => line.Length > 0));

    /// <summary>Replaces some words of a page by what the pupil really wrote: one for one, or all of them together when their number changes.</summary>
    /// <param name="numbers">The words to replace, as <see cref="Number"/> counts them.</param>
    /// <param name="text">Empty to erase the words.</param>
    public static string Rewrite(string lines, IReadOnlyList<int> numbers, string text)
    {
        var numbered = Number(Parse(lines));
        var texts = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        var wasDoubtful = numbered.SelectMany(line => line).Any(w => w.Word.WasDoubtful && numbers.Contains(w.Number));
        return Format(numbered.Select(line => line.SelectMany(w => Replace(w.Number, w.Word)).ToList()).Where(line => line.Count > 0));

        IEnumerable<ReadWord> Replace(int number, ReadWord word)
        {
            if (!numbers.Contains(number)) return [word];
            if (texts.Length == numbers.Count) return [word.Rewrite(texts[numbers.Count(n => n < number)])];
            return number == numbers.Min() ? texts.Select(t => new ReadWord(t, null, false, Place: word.Place, WasDoubtful: wasDoubtful)) : [];
        }
    }

    /// <summary>The words of a page with their numbers, counted from its top, those set aside included.</summary>
    public static IReadOnlyList<IReadOnlyList<(int Number, ReadWord Word)>> Number(IReadOnlyList<IReadOnlyList<ReadWord>> lines)
    {
        var number = 0;
        return [.. lines.Select(line => line.Select(word => (number++, word)).ToList())];
    }

    public static IReadOnlyList<IReadOnlyList<ReadWord>> Parse(string lines) => JsonSerializer.Deserialize<List<List<ReadWord>>>(lines)!;
}
