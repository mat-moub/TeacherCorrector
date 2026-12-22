using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace TeacherCorrector.Api.Services;

/// <summary>A refusal with a message meant for the person using the application.</summary>
public sealed class SchoolException(int statusCode, string message) : Exception(message)
{
    public int StatusCode { get; } = statusCode;

    public static SchoolException NotFound() => new(StatusCodes.Status404NotFound, "Cet élément n'existe pas ou vous n'y avez pas accès.");

    public static SchoolException Invalid(string message) => new(StatusCodes.Status400BadRequest, message);

    public static SchoolException Unavailable(string message) => new(StatusCodes.Status503ServiceUnavailable, message);

    public static SchoolException Conflict(string message) => new(StatusCodes.Status409Conflict, message);
}

public sealed class SchoolExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not SchoolException refusal) return false;
        httpContext.Response.StatusCode = refusal.StatusCode;
        await httpContext.Response.WriteAsJsonAsync(new ProblemDetails { Status = refusal.StatusCode, Detail = refusal.Message }, cancellationToken);
        return true;
    }
}
