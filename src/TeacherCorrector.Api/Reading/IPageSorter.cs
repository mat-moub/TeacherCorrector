using TeacherCorrector.Api.Foundry;

namespace TeacherCorrector.Api.Reading;

/// <summary>The pupil's name as written on a copy. Pupils often write their first name only.</summary>
public sealed record PupilName(string FirstName, string LastName)
{
    public const int MaxPartLength = 100;

    /// <summary>Null when nothing was read. A last name alone stands for the first one, the only one that is required.</summary>
    public static PupilName? From(string? firstName, string? lastName)
    {
        string[] parts = [.. new[] { firstName, lastName }.Select(Clean).Where(p => p.Length > 0)];
        return parts.Length == 0 ? null : new(parts[0], parts.ElementAtOrDefault(1) ?? "");
    }

    private static string Clean(string? part)
    {
        var text = part?.Trim() ?? "";
        return text.Any(char.IsLetter) ? text[..Math.Min(text.Length, MaxPartLength)] : "";
    }
}

/// <param name="Name">Null when no name is written on the page.</param>
/// <param name="Outside">The positions of the words that are not the pupil's text, counted from 0 through the whole page.</param>
public sealed record PageParts(PupilName? Name, IReadOnlySet<int> Outside);

/// <summary>Tells the pupil's text from what stands around it. It only points at words and never rewrites them.</summary>
public interface IPageSorter
{
    /// <summary>Sorts the words of one page.</summary>
    /// <exception cref="HttpRequestException">The service did not give a usable answer.</exception>
    Task<PageParts> SortAsync(PagePhoto photo, IReadOnlyList<IReadOnlyList<ReadWord>> lines, CancellationToken ct);
}
