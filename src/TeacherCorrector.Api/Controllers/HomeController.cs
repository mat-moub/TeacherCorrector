using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TeacherCorrector.Api.Contracts;
using TeacherCorrector.Api.Services;

namespace TeacherCorrector.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/home")]
public sealed class HomeController(HomeService home) : ControllerBase
{
    [HttpGet]
    public Task<HomeDto> GetAsync(CancellationToken ct) => home.GetAsync(ct);
}
