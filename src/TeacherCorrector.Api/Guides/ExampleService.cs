using Microsoft.EntityFrameworkCore;
using TeacherCorrector.Api.Auth;
using TeacherCorrector.Api.Data;
using TeacherCorrector.Api.Services;

namespace TeacherCorrector.Api.Guides;

/// <summary>Gives a teacher the example class to practice on, and takes it away with everything in it.</summary>
public sealed class ExampleService(AppDbContext db, SchoolAccess access, SubmissionService submissions, IPageStore store, ICurrentUser current, TimeProvider clock)
{
    /// <summary>Creates the class anew, its copies waiting to be checked.</summary>
    public async Task CreateAsync(CancellationToken ct)
    {
        await DeleteAsync(ct);
        var classroom = new Classroom { Name = ExampleDictation.ClassroomName, Level = SchoolLevel.CE2, TeacherId = current.Id, IsExample = true };
        var assignment = new Assignment { Title = ExampleDictation.Title, GivenOn = SchoolCalendar.Today(clock), ReferenceText = ExampleDictation.Text };
        classroom.Assignments.Add(assignment);
        var keys = new List<string>();
        try
        {
            foreach (var copy in ExampleDictation.Copies)
            {
                await using var photo = copy.OpenPhoto();
                keys.Add(await store.SaveAsync(photo, ct));
                var student = new Student { FirstName = copy.FirstName, LastName = copy.LastName };
                classroom.Students.Add(student);
                assignment.Submissions.Add(ToSubmission(student, copy, keys[^1]));
            }

            db.Classrooms.Add(classroom);
            await db.SaveChangesAsync(ct);
        }
        catch
        {
            foreach (var key in keys) store.Delete(key);
            throw;
        }
    }

    /// <summary>Removes the example of the person asking, with its copies and photos. Does nothing without one.</summary>
    public Task DeleteAsync(CancellationToken ct)
    {
        var teacherId = current.Id;
        return RemoveAsync(access.Classrooms.Where(c => c.IsExample && c.TeacherId == teacherId), ct);
    }

    /// <summary>For an account about to be deleted. The example holds no real pupil, hence no access check.</summary>
    public Task DeleteOfAsync(string teacherId, CancellationToken ct) => RemoveAsync(db.Classrooms.Where(c => c.IsExample && c.TeacherId == teacherId), ct);

    private async Task RemoveAsync(IQueryable<Classroom> examples, CancellationToken ct)
    {
        var classrooms = await examples.Include(c => c.Students).Include(c => c.Assignments).AsSplitQuery().ToListAsync(ct);
        if (classrooms.Count == 0) return;
        var ids = classrooms.ConvertAll(c => c.Id);
        db.Students.RemoveRange(classrooms.SelectMany(c => c.Students));
        db.Assignments.RemoveRange(classrooms.SelectMany(c => c.Assignments));
        db.Classrooms.RemoveRange(classrooms);
        await submissions.SaveDeletionAsync(s => ids.Contains(s.Assignment!.ClassroomId), ct);
    }

    private Submission ToSubmission(Student student, ExampleCopy copy, string storageKey)
    {
        var submission = new Submission { Student = student, CreatedUtc = clock.GetUtcNow().UtcDateTime };
        submission.Pages.Add(new()
        {
            Number = 1,
            StorageKey = storageKey,
            ContentType = ExampleCopy.PhotoType,
            ReadingStatus = ReadingStatus.Done,
            Reading = new() { Lines = copy.ReadLines() }
        });
        return submission;
    }
}
