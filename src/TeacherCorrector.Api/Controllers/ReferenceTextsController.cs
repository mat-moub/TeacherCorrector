using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TeacherCorrector.Api.Contracts;
using TeacherCorrector.Api.Grading;

namespace TeacherCorrector.Api.Controllers;

/// <summary>Proposes a dictated text. Nothing is saved: the teacher reads it over in the form of the assignment.</summary>
[ApiController]
[Authorize]
[Route("api")]
public sealed class ReferenceTextsController(ReferenceTextService texts) : ControllerBase
{
    [HttpPost("reference-text/photo")]
    [RequestSizeLimit(30 * 1024 * 1024)]
    public async Task<ReferenceTextDto> ReadAsync(IFormFile file, CancellationToken ct)
    {
        await using var photo = file.OpenReadStream();
        return new(await texts.ReadAsync(photo, ct));
    }

    /// <summary>A POST because every call asks the chat model again.</summary>
    [HttpPost("assignments/{assignmentId:int}/reference-text")]
    public async Task<ReferenceTextDto> DeduceAsync(int assignmentId, CancellationToken ct) => new(await texts.DeduceAsync(assignmentId, ct));
}
