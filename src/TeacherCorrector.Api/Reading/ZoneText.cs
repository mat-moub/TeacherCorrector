using System.Text.Json;
using System.Text.Json.Serialization;

namespace TeacherCorrector.Api.Reading;

/// <summary>The form in which the zones of a page are kept in the database.</summary>
public static class ZoneText
{
    /// <summary>The kinds by their names: their order can change.</summary>
    private static readonly JsonSerializerOptions Options = new() { Converters = { new JsonStringEnumConverter() } };

    public static string Format(IEnumerable<PageZone> zones) => JsonSerializer.Serialize(zones, Options);

    public static IReadOnlyList<PageZone> Parse(string zones) => JsonSerializer.Deserialize<List<PageZone>>(zones, Options)!;
}
