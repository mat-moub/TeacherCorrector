using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TeacherCorrector.Api.Auth;
using TeacherCorrector.Api.Contracts;
using TeacherCorrector.Api.Data;
using TeacherCorrector.Api.Foundry;
using TeacherCorrector.Api.Grading;
using TeacherCorrector.Api.Reading;

namespace TeacherCorrector.Api.Services;

/// <summary>What the first screen shows: the copies waiting for the teacher, then the classes. The example is not part of it.</summary>
public sealed class HomeService(SchoolAccess access, ICurrentUser current, ClassResultService results, IOptions<FoundryOptions> foundry, TimeProvider clock)
{
    public async Task<HomeDto> GetAsync(CancellationToken ct)
    {
        var assignments = await ListAssignmentsAsync(ct);
        var copies = await ListWaitingCopiesAsync(ct);
        return new(FindTasks(assignments, copies), copies.Count(c => c.Reading == ReadingStatus.Pending), assignments.Exists(a => a.Copies > 0), await ListClassroomsAsync(ct));
    }

    private Task<List<GivenAssignment>> ListAssignmentsAsync(CancellationToken ct)
    {
        var userId = current.Id;
        return access.Assignments.Where(a => a.Classroom!.TeacherId == userId && !a.Classroom.IsExample).OrderByDescending(a => a.GivenOn).ThenByDescending(a => a.Id)
            .Select(a => new GivenAssignment(a.Id, a.Title, a.GivenOn, a.ReferenceText != "", a.ClassroomId, a.Classroom!.Name, a.Classroom.Students.Count, a.Submissions.Count))
            .ToListAsync(ct);
    }

    /// <summary>Every copy whose score is not approved, in the order of the class.</summary>
    private async Task<List<WaitingCopy>> ListWaitingCopiesAsync(CancellationToken ct)
    {
        var userId = current.Id;
        var rows = await access.Submissions.Where(s => s.Assignment!.Classroom!.TeacherId == userId && !s.Assignment.Classroom.IsExample && (s.Grading == null || !s.Grading.IsApproved))
            .InClassOrder()
            .Select(s => new { s.AssignmentId, s.StudentId, s.Assignment!.Kind, Pages = s.Pages.Select(p => p.ReadingStatus).ToList() }).ToListAsync(ct);
        return [.. rows.Select(r => new WaitingCopy(r.AssignmentId, r.StudentId, r.Kind, CopyReading.Of(r.Pages, foundry.Value.IsConfigured)))];
    }

    private List<HomeTaskDto> FindTasks(List<GivenAssignment> assignments, List<WaitingCopy> copies)
    {
        var waiting = copies.ToLookup(c => c.AssignmentId);
        var tasks = new List<HomeTaskDto>();
        Add(HomeTaskKind.Assign, _ => true, c => c.StudentId is null && c.Reading != ReadingStatus.Pending);
        Add(HomeTaskKind.Check, _ => true, c => c.StudentId is not null && c.Reading == ReadingStatus.Done && !c.IsReadyToGrade, opensCopy: _ => true);
        // Without the dictated text or the expected answers, the page of the assignment asks for it.
        Add(HomeTaskKind.Grade, _ => true, c => c.StudentId is not null && c.IsReadyToGrade, opensCopy: a => a.HasText);
        Add(HomeTaskKind.Retry, _ => true, c => c.StudentId is not null && c.Reading == ReadingStatus.Failed);
        AddTask(HomeTaskKind.Send, [.. FindLatest(assignments).Where(a => a.Students > a.Copies).Select(a => (a, a.Students - a.Copies, (int?)null))]);
        return tasks;

        void Add(HomeTaskKind kind, Func<GivenAssignment, bool> concerns, Func<WaitingCopy, bool> isWaiting, Func<GivenAssignment, bool>? opensCopy = null) =>
            AddTask(kind, [.. assignments.Where(concerns).Select(a => (a, Copies: waiting[a.Id].Where(isWaiting).ToList())).Where(a => a.Copies.Count > 0)
                .Select(a => (a.a, a.Copies.Count, opensCopy?.Invoke(a.a) == true ? a.Copies[0].StudentId : null))]);

        void AddTask(HomeTaskKind kind, List<(GivenAssignment Assignment, int Copies, int? StudentId)> work)
        {
            if (work.Count == 0) return;
            var (first, _, studentId) = work[0];
            tasks.Add(new(kind, work.Sum(w => w.Copies), first.Id, first.Title, first.ClassroomName, studentId, work.Count - 1));
        }
    }

    /// <summary>The last assignment given in each class. The copies missing before it will not come any more: the pupil was away.</summary>
    private IEnumerable<GivenAssignment> FindLatest(List<GivenAssignment> assignments)
    {
        var today = SchoolCalendar.Today(clock);
        return assignments.Where(a => a.GivenOn <= today).DistinctBy(a => a.ClassroomId);
    }

    private async Task<List<ClassroomSummaryDto>> ListClassroomsAsync(CancellationToken ct)
    {
        var userId = current.Id;
        var classrooms = await access.Classrooms.Where(c => !c.IsExample).OrderBy(c => c.Level).ThenBy(c => c.Name).Select(ClassroomService.ToDto).ToListAsync(ct);
        var averages = await results.AveragesAsync([.. classrooms.Select(c => c.Id)], ct);
        return [.. classrooms.Select(c => new ClassroomSummaryDto(c.Id, c.Name, c.Level, c.TeacherName, c.TeacherId == userId, c.Students, [.. averages[c.Id]]))];
    }

    /// <param name="Copies">Those that arrived, their pupil known or not.</param>
    private sealed record GivenAssignment(int Id, string Title, DateOnly GivenOn, bool HasText, int ClassroomId, string ClassroomName, int Students, int Copies);

    /// <param name="Reading">Null while reading is not set up.</param>
    private sealed record WaitingCopy(int AssignmentId, int? StudentId, AssignmentKind Kind, ReadingStatus? Reading)
    {
        public bool IsReadyToGrade => CopyReading.IsReadyToGrade(Kind, Reading);
    }
}
