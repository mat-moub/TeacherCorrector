using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TeacherCorrector.Api.Contracts;
using TeacherCorrector.Api.Data;
using TeacherCorrector.Api.Services;

namespace TeacherCorrector.Api.Controllers;

[ApiController]
[Authorize(Roles = Roles.Administrator)]
[Route("api/schools")]
public sealed class SchoolsController(SchoolService schools) : ControllerBase
{
    [HttpGet]
    public Task<List<SchoolDto>> ListAsync(CancellationToken ct) => schools.ListAsync(ct);

    [HttpPost]
    public async Task<IActionResult> OpenAsync(SchoolRequest request, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, new { Id = await schools.OpenAsync(request, ct) });

    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateAsync(int id, SchoolRequest request, CancellationToken ct)
    {
        await schools.UpdateAsync(id, request, ct);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteAsync(int id, CancellationToken ct)
    {
        await schools.DeleteAsync(id, ct);
        return NoContent();
    }
}
