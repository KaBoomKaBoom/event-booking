using System.Globalization;
using System.Threading.RateLimiting;
using EventBooking.BuildingBlocks.Observability;
using EventBooking.Gateway.ErrorHandling;
using EventBooking.Gateway.Identity;
using Microsoft.AspNetCore.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.AddServiceObservabilityLogging();
builder.Services.AddServiceObservability();
builder.Services.AddInternalServiceCredentials(builder.Configuration);
builder.Services.AddInternalRestClient<ICatalogSessionValidationClient, CatalogSessionValidationClient>(
    builder.Configuration, "ServiceCredentials:CatalogBaseUrl");
builder.Services.AddReverseProxy().LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

// Cookie-authenticated cross-origin calls need an explicit origin allow-list, never a wildcard, because
// AllowCredentials() cannot be combined with AllowAnyOrigin(). The frontend is normally same-origin (nginx
// proxies /api/ to this Gateway), so this only matters for a browser calling the Gateway directly.
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy => policy
        .WithOrigins(allowedOrigins)
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials());
});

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

// Swagger aggregation remains deferred (roadmap phase 9 remainder). See docs/components/api-gateway.md
// for current status. The gateway never routes /api/internal/*.

var app = builder.Build();

app.UseServiceObservability();
app.UseRateLimiter();
app.UseCors();
app.UseUserContextForwarding();
app.UseRouteAuthorization();
app.UseUpstreamErrorMapping();

app.MapServiceHealthEndpoints();
app.MapReverseProxy();

app.Run();
