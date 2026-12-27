using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TeacherCorrector.Api.Grading;

namespace TeacherCorrector.Api.Controllers;

/// <summary>Proposes the expected answers of a maths assignment. Nothing is saved: the teacher reads them over in its form.</summary>
[ApiController]
[Authorize]
[Route("api/answer-key")]
public sealed class AnswerKeysController(AnswerKeyService answers) : ControllerBase
{
    [HttpPost("photo")]
    [RequestSizeLimit(30 * 1024 * 1024)]
    public async Task<AnswerKeyDraft> ReadAsync(IFormFile file, CancellationToken ct) => await answers.ReadAsync(file.OpenReadStream, ct);
}
