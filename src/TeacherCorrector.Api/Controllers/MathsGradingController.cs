using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TeacherCorrector.Api.Contracts;
using TeacherCorrector.Api.Grading;

namespace TeacherCorrector.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/assignments/{assignmentId:int}/students/{studentId:int}/maths-grading")]
public sealed class MathsGradingController(MathsGradingService gradings) : ControllerBase
{
    /// <summary>A POST because the first call prepares the grading. Calling it again changes nothing the teacher did.</summary>
    [HttpPost]
    public Task<MathsGradingDto> ProposeAsync(int assignmentId, int studentId, CancellationToken ct) => gradings.ProposeAsync(assignmentId, studentId, ct);

    [HttpPut]
    public Task<MathsGradingDto> SaveAsync(int assignmentId, int studentId, MathsGradingRequest request, CancellationToken ct) =>
        gradings.SaveAsync(assignmentId, studentId, request, ct);

    /// <summary>Grades the copy anew with another worksheet of the assignment.</summary>
    [HttpPut("sheet")]
    public Task<MathsGradingDto> ChooseSheetAsync(int assignmentId, int studentId, SheetRequest request, CancellationToken ct) =>
        gradings.ChooseSheetAsync(assignmentId, studentId, request.Sheet, ct);

    /// <summary>Forgets the changes of the teacher. The next POST prepares the grading again.</summary>
    [HttpDelete]
    public async Task<IActionResult> RestartAsync(int assignmentId, int studentId, CancellationToken ct)
    {
        await gradings.RestartAsync(assignmentId, studentId, ct);
        return NoContent();
    }

    [HttpPut("approval")]
    public Task<MathsGradingDto> ApproveAsync(int assignmentId, int studentId, CancellationToken ct) => gradings.SetApprovalAsync(assignmentId, studentId, true, ct);

    [HttpDelete("approval")]
    public Task<MathsGradingDto> ReopenAsync(int assignmentId, int studentId, CancellationToken ct) => gradings.SetApprovalAsync(assignmentId, studentId, false, ct);
}
