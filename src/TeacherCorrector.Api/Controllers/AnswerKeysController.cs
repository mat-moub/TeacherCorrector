using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TeacherCorrector.Api.Grading;

namespace TeacherCorrector.Api.Controllers;

/// <summary>Proposes the expected answers of a maths assignment. Nothing is saved: the teacher reads them over in its form.</summary>
[ApiController]
[Authorize]
[Route("api")]
public sealed class AnswerKeysController(AnswerKeyService answers, CopiedWorksheetService worksheets, SourceFrameService frames) : ControllerBase
{
    [HttpPost("answer-key/photo")]
    [RequestSizeLimit(30 * 1024 * 1024)]
    public async Task<AnswerKeyDraft> ReadAsync(IFormFile file, CancellationToken ct) => await answers.ReadAsync(file.OpenReadStream, ct);

    /// <summary>Where the questions and their answers are on a photo, before they are read. The photo is not kept.</summary>
    [HttpPost("answer-key/frames")]
    [RequestSizeLimit(30 * 1024 * 1024)]
    public Task<IReadOnlyList<SourceFrame>> FindAsync(IFormFile file, CancellationToken ct) => frames.FindExercisesAsync(file.OpenReadStream, ct);

    /// <summary>One draft for each worksheet found on the copies. A POST because every call reads them again.</summary>
    [HttpPost("assignments/{assignmentId:int}/answer-key")]
    public Task<IReadOnlyList<AnswerKeyDraft>> FindAsync(int assignmentId, CancellationToken ct) => worksheets.FindAsync(assignmentId, ct);
}
