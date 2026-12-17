using System.Text.Json;

namespace TeacherCorrector.Api.Reading;

/// <summary>The form in which the lines of a page are kept in the database.</summary>
public static class ReadingText
{
    public static string Format(IEnumerable<IEnumerable<ReadWord>> lines) => JsonSerializer.Serialize(lines);

    public static IReadOnlyList<IReadOnlyList<ReadWord>> Parse(string lines) => JsonSerializer.Deserialize<List<List<ReadWord>>>(lines)!;
}
