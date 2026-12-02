using EventBooking.BuildingBlocks.Contracts;
using EventBooking.BuildingBlocks.Observability;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace EventBooking.Gateway.ErrorHandling;

/// <summary>
/// Maps YARP's default upstream-failure responses (502/503/504, written with an empty body when a
/// destination is unreachable or times out) to the shared <see cref="ProblemResponse"/> shape, per
/// 06-api-gateway-specification.md "maps upstream failures without leaking internals". Registered
/// immediately before <c>MapReverseProxy</c> so it observes the proxy's result; only rewrites the body
/// when the response has not already started (YARP occasionally streams a partial body before failing,
/// in which case this is skipped rather than corrupting the response).
/// </summary>
public sealed class UpstreamErrorMappingMiddleware(RequestDelegate next)
{
    private static readonly int[] UpstreamFailureStatusCodes =
    [
        StatusCodes.Status502BadGateway,
        StatusCodes.Status503ServiceUnavailable,
        StatusCodes.Status504GatewayTimeout,
    ];

    public async Task InvokeAsync(HttpContext context, ICorrelationIdAccessor correlationIdAccessor)
    {
        await next(context);

        if (context.Response.HasStarted || !UpstreamFailureStatusCodes.Contains(context.Response.StatusCode))
        {
            return;
        }

        var status = context.Response.StatusCode;
        context.Response.ContentType = "application/problem+json";
        var problem = new ProblemResponse(
            Type: $"https://httpstatuses.io/{status}",
            Title: "dependency_unavailable",
            Status: status,
            Code: "dependency_unavailable",
            Detail: "A required upstream service is unavailable or timed out.",
            TraceId: context.TraceIdentifier,
            CorrelationId: correlationIdAccessor.CorrelationId);
        await context.Response.WriteAsJsonAsync(problem);
    }
}

public static class UpstreamErrorMappingMiddlewareExtensions
{
    public static IApplicationBuilder UseUpstreamErrorMapping(this IApplicationBuilder app) =>
        app.UseMiddleware<UpstreamErrorMappingMiddleware>();
}
