using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TeacherCorrector.Api.Services;

namespace TeacherCorrector.Api.Controllers;

[ApiController]
[Authorize]
[Route("api")]
public sealed class PagesController(SubmissionService submissions) : ControllerBase
{
    /// <summary>One photo per request, so that a failed one is sent again alone.</summary>
    [HttpPost("assignments/{assignmentId:int}/students/{studentId:int}/pages")]
    [RequestSizeLimit(30 * 1024 * 1024)]
    public async Task<IActionResult> AddAsync(int assignmentId, int studentId, IFormFile file, CancellationToken ct)
    {
        await using var photo = file.OpenReadStream();
        return StatusCode(StatusCodes.Status201Created, new { Id = await submissions.AddPageAsync(assignmentId, studentId, photo, ct) });
    }

    [HttpGet("pages/{id:int}/image")]
    public async Task<IActionResult> ImageAsync(int id, CancellationToken ct)
    {
        var image = await submissions.OpenPageAsync(id, ct);
        Response.Headers.CacheControl = "private, no-store";
        Response.Headers.XContentTypeOptions = "nosniff";
        return File(image.Content, image.ContentType);
    }

    [HttpDelete("pages/{id:int}")]
    public async Task<IActionResult> DeleteAsync(int id, CancellationToken ct)
    {
        await submissions.DeletePageAsync(id, ct);
        return NoContent();
    }
}
