using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TeacherCorrector.Api.Contracts;
using TeacherCorrector.Api.Demo;
using TeacherCorrector.Api.Reading;
using TeacherCorrector.Api.Services;

namespace TeacherCorrector.Api.Controllers;

[ApiController]
[Authorize]
[Route("api")]
public sealed class PagesController(SubmissionService submissions, PageReadingService readings, PageZoneService zones) : ControllerBase
{
    private const int MaxPhotoBytes = 30 * 1024 * 1024;

    /// <summary>One photo per request, so that a failed one is sent again alone.</summary>
    [OpenToDemo]
    [HttpPost("assignments/{assignmentId:int}/students/{studentId:int}/pages")]
    [RequestSizeLimit(MaxPhotoBytes)]
    public async Task<IActionResult> AddAsync(int assignmentId, int studentId, IFormFile file, CancellationToken ct)
    {
        await using var photo = file.OpenReadStream();
        return StatusCode(StatusCodes.Status201Created, new { Id = await submissions.AddPageAsync(assignmentId, studentId, photo, ct) });
    }

    /// <summary>A photo whose pupil will be recognized by the name on it. The next pages of the same copy give the number received for the first.</summary>
    [HttpPost("assignments/{assignmentId:int}/pages")]
    [RequestSizeLimit(MaxPhotoBytes)]
    public async Task<IActionResult> AddUnassignedAsync(int assignmentId, int? copyId, IFormFile file, CancellationToken ct)
    {
        await using var photo = file.OpenReadStream();
        var added = await submissions.AddUnassignedPageAsync(assignmentId, copyId, photo, ct);
        return StatusCode(StatusCodes.Status201Created, new { Id = added.PageId, added.CopyId });
    }

    [OpenToDemo]
    [HttpGet("pages/{id:int}/image")]
    public async Task<IActionResult> ImageAsync(int id, CancellationToken ct)
    {
        var image = await submissions.OpenPageAsync(id, ct);
        Response.Headers.CacheControl = "private, no-store";
        Response.Headers.XContentTypeOptions = "nosniff";
        return File(image.Content, image.ContentType);
    }

    /// <summary>Another photo in the place of this one. The answer gives the number of the page that takes over.</summary>
    [OpenToDemo]
    [HttpPut("pages/{id:int}/image")]
    [RequestSizeLimit(MaxPhotoBytes)]
    public async Task<IActionResult> ReplaceAsync(int id, IFormFile file, CancellationToken ct)
    {
        await using var photo = file.OpenReadStream();
        return Ok(new { Id = await submissions.ReplacePageAsync(id, photo, ct) });
    }

    [OpenToDemo]
    [HttpGet("pages/{id:int}/reading")]
    public Task<PageReadingDto> ReadingAsync(int id, CancellationToken ct) => readings.GetAsync(id, ct);

    [OpenToDemo]
    [HttpPut("pages/{id:int}/reading")]
    public async Task<IActionResult> SaveReadingAsync(int id, PageReadingRequest request, CancellationToken ct)
    {
        await readings.SaveAsync(id, request, ct);
        return NoContent();
    }

    /// <summary>Cuts a page of maths otherwise. The zones that change are read before the answer. A trial has no maths.</summary>
    [HttpPut("pages/{id:int}/zones")]
    public async Task<IActionResult> ChangeZonesAsync(int id, PageZonesRequest request, CancellationToken ct)
    {
        await zones.ChangeAsync(id, request, ct);
        return NoContent();
    }

    /// <summary>Reads again the pages of a copy that could not be read.</summary>
    [OpenToDemo]
    [HttpPost("assignments/{assignmentId:int}/students/{studentId:int}/reading")]
    public async Task<IActionResult> RetryReadingAsync(int assignmentId, int studentId, CancellationToken ct)
    {
        await readings.RetryAsync(assignmentId, studentId, ct);
        return Accepted();
    }

    [OpenToDemo]
    [HttpDelete("pages/{id:int}")]
    public async Task<IActionResult> DeleteAsync(int id, CancellationToken ct)
    {
        await submissions.DeletePageAsync(id, ct);
        return NoContent();
    }
}
