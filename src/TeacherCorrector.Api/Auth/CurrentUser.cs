using System.Security.Claims;

namespace TeacherCorrector.Api.Auth;

/// <summary>Who is asking. Services depend on this rather than on HTTP, so a background job can supply its own.</summary>
public interface ICurrentUser
{
    string Id { get; }
}

public sealed class HttpCurrentUser(IHttpContextAccessor http) : ICurrentUser
{
    public string Id => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new InvalidOperationException("No signed-in user.");

    private ClaimsPrincipal User => http.HttpContext?.User ?? throw new InvalidOperationException("No current request.");
}
