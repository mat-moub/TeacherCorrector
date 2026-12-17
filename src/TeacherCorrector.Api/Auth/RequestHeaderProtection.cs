using Microsoft.AspNetCore.Mvc;

namespace TeacherCorrector.Api.Auth;

public static class RequestHeaderProtection
{
    public const string HeaderName = "X-TeacherCorrector";

    /// <summary>
    /// Refuses changes sent without our header. Another site cannot add it to a request without a CORS approval, which
    /// is never given: with the strict cookie, this stops forged requests without a token to fetch and renew.
    /// </summary>
    public static IApplicationBuilder UseRequestHeaderProtection(this IApplicationBuilder app) => app.Use(async (context, next) =>
    {
        var method = context.Request.Method;
        var reads = HttpMethods.IsGet(method) || HttpMethods.IsHead(method) || HttpMethods.IsOptions(method);
        if (!reads && !context.Request.Headers.ContainsKey(HeaderName))
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            await context.Response.WriteAsJsonAsync(new ProblemDetails { Status = 400, Detail = "Requête refusée : rechargez la page." });
            return;
        }

        await next(context);
    });
}
