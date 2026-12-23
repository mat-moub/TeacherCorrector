using Microsoft.EntityFrameworkCore;
using TeacherCorrector.Api.Contracts;
using TeacherCorrector.Api.Data;

namespace TeacherCorrector.Api.Services;

/// <summary>Opens the schools and names who heads them. Only administrators reach it: the controller enforces the role.</summary>
public sealed class SchoolService(AppDbContext db)
{
    public Task<List<SchoolDto>> ListAsync(CancellationToken ct) =>
        db.Schools.OrderBy(s => s.Name).ThenBy(s => s.Id).Select(s => new SchoolDto(s.Id, s.Name, s.HeadId)).ToListAsync(ct);

    public async Task<int> OpenAsync(SchoolRequest request, CancellationToken ct)
    {
        var head = await FindHeadAsync(request.HeadId, ct);
        var school = new School { Name = request.Name.Trim(), JoinCode = SchoolCode.Create(), HeadId = head.Id };
        head.School = school;
        await db.SaveChangesAsync(ct);
        return school.Id;
    }

    /// <summary>Renames the school or names another head. The previous one stays in it as a teacher.</summary>
    public async Task UpdateAsync(int id, SchoolRequest request, CancellationToken ct)
    {
        var school = await FindAsync(id, ct);
        school.Name = request.Name.Trim();
        if (request.HeadId != school.HeadId)
        {
            var head = await FindHeadAsync(request.HeadId, ct);
            school.HeadId = head.Id;
            head.SchoolId = school.Id;
        }

        await db.SaveChangesAsync(ct);
    }

    /// <summary>Removes a school where nobody is left but its head, who keeps their account and classes.</summary>
    public async Task DeleteAsync(int id, CancellationToken ct)
    {
        var school = await FindAsync(id, ct);
        var teachers = await db.Users.Where(u => u.SchoolId == id).ToListAsync(ct);
        if (teachers.Exists(t => t.Id != school.HeadId))
            throw SchoolException.Conflict("Cette école a encore des enseignants. Son chef d'établissement doit d'abord les retirer.");
        foreach (var teacher in teachers) teacher.SchoolId = null;
        db.Schools.Remove(school);
        await db.SaveChangesAsync(ct);
    }

    private async Task<School> FindAsync(int id, CancellationToken ct) =>
        await db.Schools.SingleOrDefaultAsync(s => s.Id == id, ct) ?? throw SchoolException.NotFound();

    /// <summary>The account named to head a school. It leaves the school it may have been in, but cannot head two.</summary>
    private async Task<ApplicationUser> FindHeadAsync(string id, CancellationToken ct)
    {
        var head = await db.Users.SingleOrDefaultAsync(u => u.Id == id && u.IsActive, ct) ?? throw SchoolException.Invalid("Ce compte n'existe plus ou est désactivé.");
        if (await db.Schools.AnyAsync(s => s.HeadId == id, ct)) throw SchoolException.Conflict("Cette personne dirige déjà une école.");
        return head;
    }
}
