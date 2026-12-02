using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace EventBooking.Gateway.Identity;

/// <summary>
/// "It validates the secure session cookie against the Catalog session/authentication endpoint...
/// forwards authenticated user context" (06-api-gateway-specification.md). Every downstream service
/// still rechecks role/ownership/business state itself (CLAUDE.md "Gateway authentication does not
/// replace service-level authorization") — these headers are only a forwarded identity assertion, not
/// an authorization decision.
/// </summary>
public static class ForwardedIdentityHeaders
{
    public const string UserId = "X-Authenticated-User-Id";
    public const string Role = "X-Authenticated-User-Role";
    public const string Status = "X-Authenticated-User-Status";
    public const string SessionCookieName = "eb_session";
}

public sealed class UserContextForwardingMiddleware(RequestDelegate next, ICatalogSessionValidationClient sessionValidationClient)
{
    public async Task InvokeAsync(HttpContext context)
    {
        // Anti-spoofing: strip anything a direct caller tried to set before we decide the real values.
        context.Request.Headers.Remove(ForwardedIdentityHeaders.UserId);
        context.Request.Headers.Remove(ForwardedIdentityHeaders.Role);
        context.Request.Headers.Remove(ForwardedIdentityHeaders.Status);

        if (context.Request.Cookies.TryGetValue(ForwardedIdentityHeaders.SessionCookieName, out var rawToken) && !string.IsNullOrEmpty(rawToken))
        {
            var result = await sessionValidationClient.ValidateAsync(rawToken, context.RequestAborted);
            if (result.Valid)
            {
                context.Request.Headers[ForwardedIdentityHeaders.UserId] = result.UserId!.Value.ToString();
                context.Request.Headers[ForwardedIdentityHeaders.Role] = result.Role;
                context.Request.Headers[ForwardedIdentityHeaders.Status] = result.Status;
            }
        }

        await next(context);
    }
}

public static class UserContextForwardingMiddlewareExtensions
{
    public static IApplicationBuilder UseUserContextForwarding(this IApplicationBuilder app) =>
        app.UseMiddleware<UserContextForwardingMiddleware>();
}
