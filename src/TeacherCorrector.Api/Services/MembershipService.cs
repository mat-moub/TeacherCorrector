using Microsoft.EntityFrameworkCore;
using TeacherCorrector.Api.Auth;
using TeacherCorrector.Api.Contracts;
using TeacherCorrector.Api.Data;

namespace TeacherCorrector.Api.Services;

/// <summary>
/// Attaches teachers to a school. Its head then sees their classes, so that only the teacher can start it, with the code
/// received from the head; both can end it, and the classes always stay with the teacher.
/// </summary>
public sealed class MembershipService(AppDbContext db, SchoolAccess access, ICurrentUser current)
{
    /// <summary>The school of the person asking, or null when they work on their own.</summary>
    public Task<MySchoolDto?> GetAsync(CancellationToken ct)
    {
        var userId = current.Id;
        return db.Users.Where(u => u.Id == userId && u.School != null).Select(u => u.School!)
            .Select(s => new MySchoolDto(s.Name, s.Head!.FirstName + " " + s.Head.LastName, s.HeadId == userId, s.HeadId == userId ? s.JoinCode : null))
            .SingleOrDefaultAsync(ct);
    }

    public Task<bool> IsHeadAsync(string userId, CancellationToken ct) => db.Schools.AnyAsync(s => s.HeadId == userId, ct);

    /// <summary>Which school a code opens and who will see the classes, for the teacher to decide.</summary>
    public async Task<SchoolPreviewDto> PreviewAsync(string code, CancellationToken ct)
    {
        var school = await FindByCodeAsync(code, ct);
        return new(school.Name, $"{school.Head!.FirstName} {school.Head.LastName}");
    }

    public async Task JoinAsync(string code, CancellationToken ct)
    {
        var school = await FindByCodeAsync(code, ct);
        var teacher = await CurrentTeacherAsync(ct);
        if (teacher.SchoolId == school.Id) return;
        if (teacher.SchoolId is not null) throw SchoolException.Conflict("Vous êtes déjà dans une école. Quittez-la avant d'en rejoindre une autre.");
        teacher.SchoolId = school.Id;
        await db.SaveChangesAsync(ct);
    }

    public async Task LeaveAsync(CancellationToken ct) => await DetachAsync(await CurrentTeacherAsync(ct), ct);

    /// <summary>For the head of the school. The others get an empty list.</summary>
    public Task<List<SchoolTeacherDto>> ListTeachersAsync(CancellationToken ct) =>
        access.Teachers.OrderBy(u => u.LastName).ThenBy(u => u.FirstName).ThenBy(u => u.Id)
            .Select(u => new SchoolTeacherDto(u.Id, u.FirstName, u.LastName, u.IsActive, db.Classrooms.Count(c => c.TeacherId == u.Id && !c.IsExample)))
            .ToListAsync(ct);

    public async Task RemoveTeacherAsync(string id, CancellationToken ct)
    {
        var teacher = await access.Teachers.SingleOrDefaultAsync(u => u.Id == id, ct) ?? throw SchoolException.NotFound();
        await DetachAsync(teacher, ct);
    }

    /// <summary>Replaces the code, when it reached the wrong people. The teachers already there stay.</summary>
    public async Task RenewCodeAsync(CancellationToken ct)
    {
        var school = await access.HeadedSchools.SingleOrDefaultAsync(ct) ?? throw SchoolException.NotFound();
        school.JoinCode = SchoolCode.Create();
        await db.SaveChangesAsync(ct);
    }

    private async Task DetachAsync(ApplicationUser teacher, CancellationToken ct)
    {
        if (await IsHeadAsync(teacher.Id, ct))
            throw SchoolException.Conflict("Un chef d'établissement ne peut pas quitter son école. L'administrateur doit d'abord nommer quelqu'un d'autre.");
        teacher.SchoolId = null;
        await db.SaveChangesAsync(ct);
    }

    private Task<ApplicationUser> CurrentTeacherAsync(CancellationToken ct)
    {
        var userId = current.Id;
        return db.Users.SingleAsync(u => u.Id == userId, ct);
    }

    private async Task<School> FindByCodeAsync(string typed, CancellationToken ct)
    {
        var code = SchoolCode.Normalize(typed);
        return await db.Schools.Include(s => s.Head).SingleOrDefaultAsync(s => s.JoinCode == code, ct)
            ?? throw SchoolException.Invalid("Aucune école n'a ce code. Vérifiez-le auprès de votre chef d'établissement.");
    }
}
