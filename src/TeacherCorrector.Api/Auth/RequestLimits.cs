using System.Net;
using System.Net.Sockets;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Mvc;

namespace TeacherCorrector.Api.Auth;

/// <summary>Slows down whoever tries passwords and codes, or has messages sent. A whole school can share one address: the limits leave room for it.</summary>
public static class RequestLimits
{
    /// <summary>A password, a link or a school code to check.</summary>
    public const string Attempts = "attempts";

    /// <summary>What sends a message.</summary>
    public const string Messages = "messages";

    public const int AttemptsPerWindow = 60;
    public const int MessagesPerWindow = 20;
    private const int NetworkBytes = 8;

    public static IServiceCollection AddRequestLimits(this IServiceCollection services) => services.AddRateLimiter(options =>
    {
        options.AddPolicy(Attempts, context => ByAddress(context, AttemptsPerWindow, TimeSpan.FromMinutes(10)));
        options.AddPolicy(Messages, context => ByAddress(context, MessagesPerWindow, TimeSpan.FromHours(1)));
        options.OnRejected = async (context, ct) =>
        {
            const int status = StatusCodes.Status429TooManyRequests;
            context.HttpContext.Response.StatusCode = status;
            await context.HttpContext.Response.WriteAsJsonAsync(new ProblemDetails { Status = status, Detail = "Trop d'essais. Réessayez un peu plus tard." }, ct);
        };
    });

    private static RateLimitPartition<string> ByAddress(HttpContext context, int permits, TimeSpan window) =>
        RateLimitPartition.GetFixedWindowLimiter(NetworkOf(context.Connection.RemoteIpAddress), _ => new() { PermitLimit = permits, Window = window });

    /// <summary>One IPv6 connection owns a whole network, and could change address at every request.</summary>
    private static string NetworkOf(IPAddress? address) => address switch
    {
        null => "unknown",
        { IsIPv4MappedToIPv6: true } => address.MapToIPv4().ToString(),
        { AddressFamily: AddressFamily.InterNetworkV6 } => Convert.ToHexString(address.GetAddressBytes().AsSpan(0, NetworkBytes)),
        _ => address.ToString()
    };
}
