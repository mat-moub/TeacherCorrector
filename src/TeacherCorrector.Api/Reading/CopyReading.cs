using TeacherCorrector.Api.Data;

namespace TeacherCorrector.Api.Reading;

/// <summary>Where the reading of a whole copy stands.</summary>
public static class CopyReading
{
    /// <summary>The page that is the furthest behind decides for the copy.</summary>
    /// <param name="pages">Where the reading of each page stands.</param>
    /// <param name="isReadingSetUp">Without it, nothing will be read: a page that waits says nothing.</param>
    public static ReadingStatus? Of(IReadOnlyCollection<ReadingStatus> pages, bool isReadingSetUp)
    {
        if (pages.Contains(ReadingStatus.Pending)) return isReadingSetUp ? ReadingStatus.Pending : null;
        if (pages.Contains(ReadingStatus.Failed)) return ReadingStatus.Failed;
        return pages.Contains(ReadingStatus.Done) ? ReadingStatus.Done : ReadingStatus.Checked;
    }

    /// <summary>
    /// Whether a copy can be graded. In a dictation, a word misread is a mistake: every doubt is settled first. In maths,
    /// the grading itself shows the doubts that can change an answer.
    /// </summary>
    public static bool IsReadyToGrade(AssignmentKind kind, ReadingStatus? reading) =>
        reading == ReadingStatus.Checked || (kind == AssignmentKind.Maths && reading == ReadingStatus.Done);
}
