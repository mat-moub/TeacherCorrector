using System.Text.Json;

namespace TeacherCorrector.Api.Reading;

/// <summary>The form in which the lines of a page are kept in the database.</summary>
public static class ReadingText
{
    public static string Format(IEnumerable<IEnumerable<ReadWord>> lines) => JsonSerializer.Serialize(lines);

    /// <summary>What the pupil wrote for the assignment, without the words set aside.</summary>
    public static string PupilText(IEnumerable<string> pages) =>
        string.Join('\n', pages.SelectMany(Parse).Select(line => string.Join(' ', line.Where(w => !w.IsSetAside).Select(w => w.Text))).Where(line => line.Length > 0));

    public static IReadOnlyList<IReadOnlyList<ReadWord>> Parse(string lines) => JsonSerializer.Deserialize<List<List<ReadWord>>>(lines)!;
}
