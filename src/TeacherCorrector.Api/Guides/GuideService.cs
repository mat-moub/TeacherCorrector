using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TeacherCorrector.Api.Auth;
using TeacherCorrector.Api.Contracts;
using TeacherCorrector.Api.Data;
using TeacherCorrector.Api.Foundry;
using TeacherCorrector.Api.Grading;
using TeacherCorrector.Api.Reading;
using TeacherCorrector.Api.Services;

namespace TeacherCorrector.Api.Guides;

/// <summary>
/// Tells how far a teacher is in the discovery of each feature. The steps come from what they have already done in their
/// own classes: nothing is kept but the guides they no longer want to see.
/// </summary>
public sealed class GuideService(AppDbContext db, SchoolAccess access, ICurrentUser current, IOptions<FoundryOptions> foundry)
{
    public async Task<GuidesDto> GetAsync(CancellationToken ct)
    {
        var userId = current.Id;
        var hidden = await db.Users.Where(u => u.Id == userId).Select(u => u.HiddenGuides).SingleAsync(ct);
        return new(await FollowDictationAsync(hidden.HasFlag(Guide.Dictation), ct), await FollowClassroomAsync(hidden.HasFlag(Guide.Classroom), ct));
    }

    public async Task HideAsync(Guide guide, CancellationToken ct)
    {
        var userId = current.Id;
        var user = await db.Users.SingleAsync(u => u.Id == userId, ct);
        user.HiddenGuides |= guide;
        await db.SaveChangesAsync(ct);
    }

    /// <summary>Follows the dictation that is the furthest along; at the same step, a real one before the example, then the last one given.</summary>
    private async Task<DictationGuideDto> FollowDictationAsync(bool isHidden, CancellationToken ct)
    {
        var userId = current.Id;
        var dictations = await access.Assignments.Where(a => a.Classroom!.TeacherId == userId && a.Kind == AssignmentKind.Dictation)
            .OrderBy(a => a.Classroom!.IsExample).ThenByDescending(a => a.GivenOn).ThenByDescending(a => a.Id)
            .Select(a => new
            {
                a.Id,
                a.Title,
                a.ReferenceText,
                ClassroomName = a.Classroom!.Name,
                a.Classroom.IsExample,
                HasCopies = a.Submissions.Any(),
                HasChecked = a.Submissions.Any(s => s.Pages.All(p => p.ReadingStatus == ReadingStatus.Checked)),
                HasApproved = a.Submissions.Any(s => s.Grading!.IsApproved)
            }).ToListAsync(ct);
        var followed = dictations.MaxBy(d => StepsDone(d.HasCopies, d.HasChecked, d.HasApproved));
        if (followed is null) return new(0, isHidden, null);

        var steps = StepsDone(followed.HasCopies, followed.HasChecked, followed.HasApproved);
        var (studentId, isReading) = await FindNextCopyAsync(followed.Id, steps, ct);
        return new(steps, isHidden, new(followed.Id, followed.Title, followed.ClassroomName, DictationText.CountWords(followed.ReferenceText), followed.IsExample, studentId, isReading));
    }

    private static int StepsDone(bool hasCopies, bool hasChecked, bool hasApproved) => (hasCopies, hasChecked, hasApproved) switch
    {
        (_, _, true) => DictationGuideDto.Steps,
        (_, true, _) => 3,
        (true, _, _) => 2,
        _ => 1
    };

    /// <summary>The first pupil whose copy waits for the next step, and whether the copies are still being read.</summary>
    private async Task<(int? StudentId, bool IsReading)> FindNextCopyAsync(int assignmentId, int stepsDone, CancellationToken ct)
    {
        if (stepsDone is not (2 or 3)) return (null, false);
        var copies = (await db.Submissions.Where(s => s.AssignmentId == assignmentId)
            .OrderBy(s => s.Student!.LastName).ThenBy(s => s.Student!.FirstName).ThenBy(s => s.StudentId)
            .Select(s => new { s.StudentId, Pages = s.Pages.Select(p => p.ReadingStatus).ToList() }).ToListAsync(ct))
            .ConvertAll(c => (c.StudentId, Reading: CopyReading.Of(c.Pages, foundry.Value.IsConfigured)));
        var wanted = stepsDone == 2 ? ReadingStatus.Done : ReadingStatus.Checked;
        return (copies.Find(c => c.StudentId is not null && c.Reading == wanted).StudentId, copies.TrueForAll(c => c.Reading == ReadingStatus.Pending));
    }

    /// <summary>Follows the class that is the furthest along. The example does not count: it is not their class.</summary>
    private async Task<ClassroomGuideDto> FollowClassroomAsync(bool isHidden, CancellationToken ct)
    {
        var userId = current.Id;
        var classrooms = await access.Classrooms.Where(c => c.TeacherId == userId && !c.IsExample).OrderByDescending(c => c.Id)
            .Select(c => new { c.Id, c.Name, Students = c.Students.Count, HasResults = c.Assignments.Any(a => a.Kind == AssignmentKind.Dictation && a.Submissions.Any(s => s.Grading!.IsApproved)) })
            .ToListAsync(ct);
        var followed = classrooms.MaxBy(c => c.HasResults ? 3 : c.Students > 0 ? 2 : 1);
        if (followed is null) return new(0, isHidden, null);
        return new(followed.HasResults ? ClassroomGuideDto.Steps : followed.Students > 0 ? 2 : 1, isHidden, new(followed.Id, followed.Name, followed.Students));
    }
}
