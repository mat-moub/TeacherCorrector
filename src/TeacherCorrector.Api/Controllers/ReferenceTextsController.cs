using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TeacherCorrector.Api.Contracts;
using TeacherCorrector.Api.Demo;
using TeacherCorrector.Api.Grading;

namespace TeacherCorrector.Api.Controllers;

/// <summary>Proposes a dictated text. Nothing is saved: the teacher reads it over in the form of the assignment.</summary>
[ApiController]
[Authorize]
[OpenToDemo]
[Route("api")]
public sealed class ReferenceTextsController(ReferenceTextService texts, SourceFrameService frames) : ControllerBase
{
    [HttpPost("reference-text/photo")]
    [RequestSizeLimit(30 * 1024 * 1024)]
    public async Task<ReferenceTextDto> ReadAsync(IFormFile file, CancellationToken ct) => new(await texts.ReadAsync(file.OpenReadStream, ct));

    /// <summary>Where the text is on a photo, before it is read. The photo is not kept.</summary>
    [HttpPost("reference-text/frames")]
    [RequestSizeLimit(30 * 1024 * 1024)]
    public Task<IReadOnlyList<SourceFrame>> FindAsync(IFormFile file, CancellationToken ct) => frames.FindTextAsync(file.OpenReadStream, ct);

    /// <summary>A POST because every call asks the chat model again.</summary>
    [HttpPost("assignments/{assignmentId:int}/reference-text")]
    public async Task<ReferenceTextDto> DeduceAsync(int assignmentId, CancellationToken ct) => new(await texts.DeduceAsync(assignmentId, ct));
}
