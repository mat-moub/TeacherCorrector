using System.ComponentModel.DataAnnotations;
using TeacherCorrector.Api.Data;
using TeacherCorrector.Api.Reading;

namespace TeacherCorrector.Api.Contracts;

/// <param name="Lines">The words of the page, line by line from top to bottom. Empty until the page is read.</param>
/// <param name="Original">The same as they were read, before the teacher's corrections. Null when they were not kept.</param>
/// <param name="Zones">How a page of maths is cut. Null for a dictation, and until the page is read.</param>
/// <param name="FoundZones">The zones as they were found, before the teacher changed them. Null when they were not kept.</param>
public sealed record PageReadingDto(ReadingStatus Status, IReadOnlyList<IReadOnlyList<ReadWord>> Lines, IReadOnlyList<IReadOnlyList<ReadWord>>? Original,
    IReadOnlyList<PageZone>? Zones, IReadOnlyList<PageZone>? FoundZones);

/// <summary>A word as the teacher leaves it: still doubtful while they have not looked at it.</summary>
public sealed record WordRequest([Required, StringLength(100), RegularExpression(@"\S+")] string Text, [StringLength(100)] string? Alternative, bool IsDoubtful, bool IsSetAside = false,
    PlaceRequest? Place = null, bool WasDoubtful = false, bool IsExtra = false, [Range(0, 100)] int? Zone = null)
{
    public ReadWord ToWord() => new(Text, Alternative, IsDoubtful, IsSetAside, Place?.ToPlace(), WasDoubtful, IsExtra, Zone);
}

/// <summary>Where the word is on the photo, sent back as it was received.</summary>
public sealed record PlaceRequest([Range(0, 1)] double Left, [Range(0, 1)] double Top, [Range(0, 1)] double Width, [Range(0, 1)] double Height)
{
    public WordPlace ToPlace() => new(Left, Top, Width, Height);
}

/// <param name="IsChecked">The teacher approves the whole page. False saves a check that is not finished.</param>
public sealed record PageReadingRequest([Required, MaxLength(300)] IReadOnlyList<IReadOnlyList<WordRequest>> Lines, bool IsChecked);

/// <param name="Exercise">The number of the exercise answered there, put before the letters of its questions.</param>
public sealed record ZoneRequest(ZoneKind Kind, [RegularExpression("[0-9]{1,2}")] string? Exercise, [Required] PlaceRequest Place)
{
    public PageZone ToZone() => new(Kind, string.IsNullOrEmpty(Exercise) ? null : Exercise, Place.ToPlace().Widen(0, 0));
}

/// <param name="Zones">All those of the page: one that is not there any more is deleted.</param>
public sealed record PageZonesRequest([Required, MaxLength(30)] IReadOnlyList<ZoneRequest> Zones);
