namespace TeacherCorrector.Api.Reading;

/// <summary>What stands on a part of a photographed page.</summary>
public enum ZoneKind
{
    /// <summary>What the pupil wrote outside of any worksheet.</summary>
    Answers,

    /// <summary>A worksheet on which the pupil answered.</summary>
    FilledSheet,

    /// <summary>A worksheet without any answer, glued beside the pupil's own.</summary>
    BlankSheet,

    /// <summary>A piece of another copy that the photo caught.</summary>
    OtherSheet,

    /// <summary>The name, the date, the title, the drawings, the notes of the teacher.</summary>
    Around
}

/// <param name="Exercise">The number of the exercise answered there. Null when it is not known, or when there are several.</param>
/// <param name="Place">On the photo as a browser shows it.</param>
public sealed record PageZone(ZoneKind Kind, string? Exercise, WordPlace Place)
{
    /// <summary>The only zone of a page that was not cut.</summary>
    public static readonly PageZone Whole = new(ZoneKind.Answers, null, WordPlace.WholePhoto);

    /// <summary>Whether the pupil's work is there.</summary>
    public bool IsWork => Kind is ZoneKind.Answers or ZoneKind.FilledSheet;

    /// <summary>Whether what is there is read. The text of a blank worksheet is set aside: it tells which one the pupil had.</summary>
    public bool IsRead => IsWork || Kind == ZoneKind.BlankSheet;

    /// <summary>
    /// Whether what is written there would spoil the reading of the pupil's work: beside a printed calculation, the chat
    /// model reads the right answer instead of the pupil's.
    /// </summary>
    public bool IsMisleading => Kind is ZoneKind.BlankSheet or ZoneKind.OtherSheet;
}

/// <param name="Name">Null when no name is written on the page.</param>
public sealed record PageZones(PupilName? Name, IReadOnlyList<PageZone> Zones);
