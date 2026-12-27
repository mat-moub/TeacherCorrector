namespace TeacherCorrector.Api.Reading;

/// <summary>
/// Puts the lines of the zones just read in the place of the former ones. Those of the other zones stay as the teacher left
/// them.
/// </summary>
public sealed class ZonedLines
{
    private readonly IReadOnlyList<PageZone> former;
    private readonly IReadOnlyList<PageZone> zones;
    private readonly IReadOnlyDictionary<int, IReadOnlyList<IReadOnlyList<ReadWord>>> read;

    /// <param name="former">The zones when the lines were read.</param>
    /// <param name="zones">The zones now.</param>
    /// <param name="read">The lines of the zones just read, by the number of their zone.</param>
    public ZonedLines(IReadOnlyList<PageZone> former, IReadOnlyList<PageZone> zones, IReadOnlyDictionary<int, IReadOnlyList<IReadOnlyList<ReadWord>>> read)
    {
        this.former = former;
        this.zones = zones;
        this.read = read;
    }

    private int FirstWork => zones.Index().First(z => z.Item.IsWork).Index;

    /// <param name="lines">As they are kept in the database.</param>
    public string Replace(string lines)
    {
        var placed = new List<(int Zone, IReadOnlyList<ReadWord> Line)>();
        int? above = FirstWork;
        foreach (var line in ReadingText.Parse(lines))
        {
            above = FindZone(line, above);
            if (above is not { } zone) continue;
            placed.Add((zone, [.. line.Select(word => word with { Zone = Move(word.Zone) })]));
        }

        placed.AddRange(read.SelectMany(zone => zone.Value.Select(line => (zone.Key, line))));

        // What is printed comes last, as when the whole page is read.
        return ReadingText.Format(placed.OrderByDescending(p => zones[p.Zone].IsWork).ThenBy(p => p.Zone).Select(p => p.Line));
    }

    /// <summary>The zone that a line goes with now. Null when the line goes away.</summary>
    /// <param name="line">One of the former lines.</param>
    /// <param name="above">The zone of the line above, which one without a zone nor a place follows. Null when it goes away.</param>
    private int? FindZone(IReadOnlyList<ReadWord> line, int? above)
    {
        if (line.FirstOrDefault(w => w.Zone is not null) is { } word) return Move(word.Zone);

        // Only the second reader saw it: it was read again if it is in a zone that changed.
        var places = line.Select(w => w.Place).OfType<WordPlace>().ToList();
        if (places.Count == 0) return above;
        var place = places.Aggregate((all, next) => all.Union(next));
        return zones.Except(former).Any(zone => zone.Place.Holds(place)) ? null : above ?? FirstWork;
    }

    private int? Move(int? zone) => zone is { } number && number < former.Count && zones.Index().FirstOrDefault(z => z.Item == former[number]) is { Item: not null } moved ? moved.Index : null;
}
