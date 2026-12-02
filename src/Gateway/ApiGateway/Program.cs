using System.Globalization;
using System.Threading.RateLimiting;
using EventBooking.BuildingBlocks.Observability;
using EventBooking.Gateway.Identity;
using Microsoft.AspNetCore.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddServiceObservability();
builder.Services.AddInternalServiceCredentials(builder.Configuration);
builder.Services.AddInternalRestClient<ICatalogSessionValidationClient, CatalogSessionValidationClient>(
    builder.Configuration, "ServiceCredentials:CatalogBaseUrl");
builder.Services.AddReverseProxy().LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

var rateLimiting = builder.Configuration.GetSection("RateLimiting");
var permitLimit = rateLimiting.GetValue("PermitLimit", 100);
var windowSeconds = rateLimiting.GetValue("WindowSeconds", 60);

// Gateway-only coarse policy: 100 requests/minute/IP (NFR-16). The owning service still re-validates
// role, ownership and state; this limiter protects the whole platform from abuse, not business rules.
builder.Services.AddRateLimiter(options =>
{
    options.OnRejected = (context, cancellationToken) =>
    {
        context.HttpContext.Response.Headers.RetryAfter = windowSeconds.ToString(CultureInfo.InvariantCulture);
        context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        return ValueTask.CompletedTask;
    };

    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
    {
        var clientKey = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return RateLimitPartition.GetFixedWindowLimiter(clientKey, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = permitLimit,
            Window = TimeSpan.FromSeconds(windowSeconds),
            QueueLimit = 0,
        });
    });
});

// Coarse route policy enforcement and Swagger aggregation are added in a later implementation phase
// (roadmap phase 9). See docs/components/api-gateway.md for current status. The gateway never routes
// /api/internal/*.

var app = builder.Build();

app.UseServiceObservability();
app.UseRateLimiter();
app.UseUserContextForwarding();

app.MapServiceHealthEndpoints();
app.MapReverseProxy();

app.Run();
