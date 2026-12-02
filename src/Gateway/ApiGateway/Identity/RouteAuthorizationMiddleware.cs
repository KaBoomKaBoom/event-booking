using EventBooking.BuildingBlocks.Contracts;
using EventBooking.BuildingBlocks.Observability;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace EventBooking.Gateway.Identity;

/// <summary>Coarse access level for a route, per 06-api-gateway-specification.md's route table.</summary>
public enum RouteAccess
{
    Public,
    Authenticated,
    Organizer,
    Administrator,
}

/// <summary>
/// Enforces the Gateway's own coarse route policy (06-api-gateway-specification.md "owns no business data
/// and performs no business authorization beyond coarse route policy"). Runs after
/// <see cref="UserContextForwardingMiddleware"/>, so a valid session has already produced the forwarded
/// identity headers this middleware reads. This is deliberately coarse: the owning service still rechecks
/// role, ownership, and business state itself (CLAUDE.md "Gateway authentication does not replace
/// service-level authorization") — e.g. event/booking ownership, organizer-owns-this-event for reports, and
/// ticket-scanner authorization all remain service-level checks this middleware cannot see.
/// </summary>
public sealed class RouteAuthorizationMiddleware(RequestDelegate next)
{
    // Ordered, first-match-wins. GET on events/festivals is public (published listing/detail); every other
    // verb on those paths is a write and requires at least Organizer, per the specification's "writes
    // require service ownership checks" (the ownership check itself is Catalog's job, not the Gateway's).
    private static readonly (PathString Prefix, string? Method, RouteAccess Access)[] Rules =
    [
        (new PathString("/api/auth"), null, RouteAccess.Public),
        (new PathString("/api/payment-methods"), null, RouteAccess.Public),
        (new PathString("/api/events"), "GET", RouteAccess.Public),
        (new PathString("/api/festivals"), "GET", RouteAccess.Public),
        (new PathString("/api/admin"), null, RouteAccess.Administrator),
        (new PathString("/api/events"), null, RouteAccess.Organizer),
        (new PathString("/api/festivals"), null, RouteAccess.Organizer),
        (new PathString("/api/promo-codes"), null, RouteAccess.Organizer),
        (new PathString("/api/reports"), null, RouteAccess.Organizer),
        (new PathString("/api/bookings"), null, RouteAccess.Authenticated),
        (new PathString("/api/tickets"), null, RouteAccess.Authenticated),
        (new PathString("/api/payments"), null, RouteAccess.Authenticated),
        (new PathString("/api/notifications"), null, RouteAccess.Authenticated),
    ];

    public async Task InvokeAsync(HttpContext context, ICorrelationIdAccessor correlationIdAccessor)
    {
        var access = ResolveAccess(context.Request.Path, context.Request.Method);
        if (access == RouteAccess.Public)
        {
            await next(context);
            return;
        }

        var hasIdentity = context.Request.Headers.TryGetValue(ForwardedIdentityHeaders.UserId, out _);
        if (!hasIdentity)
        {
            await WriteProblemAsync(context, correlationIdAccessor, StatusCodes.Status401Unauthorized,
                "unauthorized", "Missing or invalid session.");
            return;
        }

        if (access == RouteAccess.Authenticated)
        {
            await next(context);
            return;
        }

        var role = context.Request.Headers[ForwardedIdentityHeaders.Role].ToString();
        var allowed = access switch
        {
            RouteAccess.Organizer => role is "Organizer" or "Administrator",
            RouteAccess.Administrator => role is "Administrator",
            _ => false,
        };

        if (!allowed)
        {
            await WriteProblemAsync(context, correlationIdAccessor, StatusCodes.Status403Forbidden,
                "forbidden", "This route requires a higher role than the current session has.");
            return;
        }

        await next(context);
    }

    private static RouteAccess ResolveAccess(PathString path, string method)
    {
        // Health/readiness probes (Compose healthchecks, no cookie) are not business routes.
        if (!path.StartsWithSegments("/api"))
        {
            return RouteAccess.Public;
        }

        foreach (var (prefix, requiredMethod, access) in Rules)
        {
            if (!path.StartsWithSegments(prefix))
            {
                continue;
            }

            if (requiredMethod is null || string.Equals(requiredMethod, method, StringComparison.OrdinalIgnoreCase))
            {
                return access;
            }
        }

        // Fail closed: any /api/* route not in the table above defaults to requiring authentication.
        return RouteAccess.Authenticated;
    }

    private static async Task WriteProblemAsync(
        HttpContext context, ICorrelationIdAccessor correlationIdAccessor, int status, string code, string detail)
    {
        context.Response.StatusCode = status;
        context.Response.ContentType = "application/problem+json";
        var problem = new ProblemResponse(
            Type: $"https://httpstatuses.io/{status}",
            Title: code,
            Status: status,
            Code: code,
            Detail: detail,
            TraceId: context.TraceIdentifier,
            CorrelationId: correlationIdAccessor.CorrelationId);
        await context.Response.WriteAsJsonAsync(problem);
    }
}

public static class RouteAuthorizationMiddlewareExtensions
{
    /// <summary>Must run after <see cref="UserContextForwardingMiddlewareExtensions.UseUserContextForwarding"/>
    /// (needs the forwarded identity headers) and before <c>MapReverseProxy</c>.</summary>
    public static IApplicationBuilder UseRouteAuthorization(this IApplicationBuilder app) =>
        app.UseMiddleware<RouteAuthorizationMiddleware>();
}
