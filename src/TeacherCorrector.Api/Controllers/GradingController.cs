using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TeacherCorrector.Api.Contracts;
using TeacherCorrector.Api.Demo;
using TeacherCorrector.Api.Grading;

namespace TeacherCorrector.Api.Controllers;

[ApiController]
[Authorize]
[OpenToDemo]
[Route("api/assignments/{assignmentId:int}/students/{studentId:int}/grading")]
public sealed class GradingController(GradingService gradings) : ControllerBase
{
    /// <summary>A POST because the first call prepares the grading. Calling it again changes nothing the teacher did.</summary>
    [HttpPost]
    public Task<GradingDto> ProposeAsync(int assignmentId, int studentId, CancellationToken ct) => gradings.ProposeAsync(assignmentId, studentId, ct);

    /// <summary>Apart from the grading, which does not wait for it: the chat model can take a minute to answer.</summary>
    [HttpPost("categories")]
    public Task<GradingDto> ClassifyAsync(int assignmentId, int studentId, CancellationToken ct) => gradings.ClassifyAsync(assignmentId, studentId, ct);

    [HttpPut]
    public Task<GradingDto> SaveAsync(int assignmentId, int studentId, GradingRequest request, CancellationToken ct) =>
        gradings.SaveAsync(assignmentId, studentId, request, ct);

    /// <summary>Corrects the reading of a word. The words after it can move: the grading answered replaces the one received before.</summary>
    [HttpPut("words/{position:int}")]
    public Task<GradingDto> RewriteWordAsync(int assignmentId, int studentId, int position, WordRewriteRequest request, CancellationToken ct) =>
        gradings.RewriteWordAsync(assignmentId, studentId, position, request, ct);

    /// <summary>Forgets the changes of the teacher. The next POST prepares the grading again.</summary>
    [HttpDelete]
    public async Task<IActionResult> RestartAsync(int assignmentId, int studentId, CancellationToken ct)
    {
        await gradings.RestartAsync(assignmentId, studentId, ct);
        return NoContent();
    }

    [HttpPut("approval")]
    public Task<GradingDto> ApproveAsync(int assignmentId, int studentId, CancellationToken ct) => gradings.SetApprovalAsync(assignmentId, studentId, true, ct);

    [HttpDelete("approval")]
    public Task<GradingDto> ReopenAsync(int assignmentId, int studentId, CancellationToken ct) => gradings.SetApprovalAsync(assignmentId, studentId, false, ct);
}
