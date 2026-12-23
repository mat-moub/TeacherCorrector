using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TeacherCorrector.Api.Auth;
using TeacherCorrector.Api.Contracts;
using TeacherCorrector.Api.Credits;

namespace TeacherCorrector.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/credits")]
public sealed class CreditsController(CreditService credits, ICurrentUser user) : ControllerBase
{
    /// <summary>Those of the person asking. Administrators see the others in the list of accounts.</summary>
    [HttpGet]
    public Task<CreditsDto> GetAsync(CancellationToken ct) => credits.BalanceAsync(user.Id, ct);
}
