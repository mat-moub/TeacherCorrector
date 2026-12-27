using TeacherCorrector.Api.Foundry;

namespace TeacherCorrector.Api.Reading;

/// <param name="Part">What the photo shows of the page.</param>
/// <param name="Photo">The zone alone, enlarged.</param>
public sealed record ZonePhoto(PageZone Zone, WordPlace Part, PagePhoto Photo);

/// <summary>A page as its readers receive it.</summary>
/// <param name="Name">The pupil's name, when it was found with the zones.</param>
/// <param name="Page">The whole page, without what would mislead a reader. Its places are those of the photo.</param>
/// <param name="Zones">The zones to read one by one, from top to bottom.</param>
/// <param name="Found">Every zone of the page, those to read first.</param>
public sealed record ZonedPhoto(PupilName? Name, PagePhoto Page, IReadOnlyList<ZonePhoto> Zones, IReadOnlyList<PageZone> Found)
{
    /// <summary>A page whose zones are not known: it is read whole.</summary>
    public static ZonedPhoto Whole(PagePhoto photo) => new(null, photo, [new(PageZone.Whole, WordPlace.WholePhoto, photo)], [PageZone.Whole]);
}
