using Microsoft.EntityFrameworkCore;
using TeacherCorrector.Api.Contracts;
using TeacherCorrector.Api.Data;
using TeacherCorrector.Api.Services;

namespace TeacherCorrector.Api.Grading;

/// <summary>What the scores approved in the last dictations say about a class and its pupils. A proposed score says nothing yet.</summary>
public sealed class ClassResultService(AppDbContext db, SchoolAccess access)
{
    /// <summary>Enough to see where a class is going, few enough to speak of its present level.</summary>
    private const int RecentDictations = 5;

    /// <summary>Assignments can have different scales: their scores are compared on this one.</summary>
    private const int CommonScale = 20;

    /// <summary>The averages of the last dictations of each class, the oldest first.</summary>
    public async Task<ILookup<int, DictationAverageDto>> AveragesAsync(IReadOnlyCollection<int> classroomIds, CancellationToken ct) =>
        (await ApprovedAsync(classroomIds, ct)).GroupBy(r => r.ClassroomId)
            .SelectMany(classroom => Recent(classroom).Select(dictation => (classroom.Key, Average: ToAverage(dictation))))
            .ToLookup(a => a.Key, a => a.Average);

    public async Task<ClassDashboardDto> DashboardAsync(int classroomId, CancellationToken ct)
    {
        var classroom = await access.Classrooms.Where(c => c.Id == classroomId).Select(ClassroomService.ToDto).SingleOrDefaultAsync(ct) ?? throw SchoolException.NotFound();
        var students = await db.Students.Where(s => s.ClassroomId == classroomId).OrderBy(s => s.LastName).ThenBy(s => s.FirstName).ThenBy(s => s.Id).ToListAsync(ct);
        var approved = await ApprovedAsync([classroomId], ct);
        var recent = Recent(approved);
        var latestId = recent.LastOrDefault()?.Key;
        var results = recent.SelectMany(d => d).ToLookup(r => r.StudentId);
        var mistakes = await MistakesAsync([.. recent.SelectMany(d => d).Select(r => r.SubmissionId)], ct);
        return new(classroom, approved.DistinctBy(r => r.AssignmentId).Count(), [.. recent.Select(ToAverage)], CountByKind(mistakes.SelectMany(m => m)), [.. students.Select(ToResult)]);

        StudentResultDto ToResult(Student student)
        {
            var own = results[student.Id].ToList();
            var kinds = CountByKind(own.SelectMany(r => mistakes[r.SubmissionId]));
            return new(student.Id, student.FirstName, student.LastName, own.Find(r => r.AssignmentId == latestId)?.Score, Average(own), kinds.FirstOrDefault()?.Category);
        }
    }

    private async Task<List<Result>> ApprovedAsync(IReadOnlyCollection<int> classroomIds, CancellationToken ct) =>
        await access.Submissions
            .Where(s => classroomIds.Contains(s.Assignment!.ClassroomId) && s.Assignment.Kind == AssignmentKind.Dictation && s.StudentId != null && s.Grading!.IsApproved)
            .Select(s => new Result(s.Assignment!.ClassroomId, s.AssignmentId, s.Assignment.Title, s.Assignment.GivenOn, s.Id, s.StudentId!.Value, s.Grading!.Points, s.Grading.Length))
            .ToListAsync(ct);

    /// <summary>The kinds of the counted mistakes of each copy. Those whose kind nobody told are left out.</summary>
    private async Task<ILookup<int, MistakeCategory>> MistakesAsync(IReadOnlyCollection<int> submissionIds, CancellationToken ct)
    {
        var gradings = await db.CopyGradings.Where(g => submissionIds.Contains(g.SubmissionId)).Select(g => new { g.SubmissionId, g.Dictation, g.Length }).ToListAsync(ct);
        return gradings
            .SelectMany(g => DictationScore.Counted(ComparedDictation.Parse(g.Dictation).Words, g.Length).Select(m => (g.SubmissionId, m.Category)))
            .Where(m => m.Category is not null).ToLookup(m => m.SubmissionId, m => m.Category!.Value);
    }

    private static List<IGrouping<int, Result>> Recent(IEnumerable<Result> results) =>
        [.. results.GroupBy(r => r.AssignmentId).OrderBy(d => d.First().GivenOn).ThenBy(d => d.Key).TakeLast(RecentDictations)];

    private static DictationAverageDto ToAverage(IGrouping<int, Result> dictation)
    {
        var first = dictation.First();
        return new(dictation.Key, first.Title, first.GivenOn, Average(dictation)!.Value, dictation.Count());
    }

    /// <summary>From the scores as they are shown, so that the teacher finds the same with a calculator.</summary>
    private static decimal? Average(IEnumerable<Result> results) =>
        results.Select(r => (decimal?)r.Score).Average() is { } average ? Math.Round(average, 1, MidpointRounding.AwayFromZero) : null;

    private static List<MistakeCountDto> CountByKind(IEnumerable<MistakeCategory> mistakes) =>
        [.. mistakes.GroupBy(m => m).Select(g => new MistakeCountDto(g.Key, g.Count())).OrderByDescending(m => m.Count).ThenBy(m => m.Category)];

    private sealed record Result(int ClassroomId, int AssignmentId, string Title, DateOnly GivenOn, int SubmissionId, int StudentId, int Points, int Length)
    {
        public decimal Score => DictationScore.Score(Points, Length, CommonScale);
    }
}
