using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace EventBooking.BuildingBlocks.Observability;

/// <summary>
/// Shared composition-root wiring for correlation IDs and health/readiness endpoints, used by every
/// service API and the gateway so NFR-23 (/health, /ready, correlatable logs) is met uniformly.
/// </summary>
public static class ServiceObservabilityExtensions
{
    /// <summary>Registers the correlation accessor and the health-check infrastructure. Call once per composition root.</summary>
    public static IServiceCollection AddServiceObservability(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<ICorrelationIdAccessor, HttpContextCorrelationIdAccessor>();
        services.AddTransient<CorrelationPropagationHandler>();
        services.AddHealthChecks();
        return services;
    }

    /// <summary>
    /// Makes <see cref="CorrelationIdMiddleware"/>'s logger scope actually appear in console output.
    /// Registering <c>IConfigureOptions&lt;SimpleConsoleFormatterOptions&gt;</c> on its own (measured, H6
    /// 2026-12-03) did not take effect against the formatter the default host already wires up; calling
    /// <c>AddSimpleConsole</c> here does. Call once per composition root alongside <c>AddServiceObservability</c>.
    /// </summary>
    public static ILoggingBuilder AddServiceObservabilityLogging(this ILoggingBuilder logging)
    {
        return logging.AddSimpleConsole(options => options.IncludeScopes = true);
    }

    /// <summary>Must run before endpoint routing so every response, including errors, carries the correlation header.</summary>
    public static IApplicationBuilder UseServiceObservability(this IApplicationBuilder app)
    {
        return app.UseMiddleware<CorrelationIdMiddleware>();
    }

    /// <summary>
    /// Maps liveness at <c>/health</c> (process is up) and readiness at <c>/ready</c> (dependencies registered
    /// as readiness-tagged health checks are reachable: database, internal REST destinations, RabbitMQ, Redis).
    /// Health responses never include connection strings or other configuration values.
    /// </summary>
    public static IEndpointRouteBuilder MapServiceHealthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapHealthChecks("/health", new HealthCheckOptions
        {
            Predicate = _ => false,
        });

        endpoints.MapHealthChecks("/ready", new HealthCheckOptions
        {
            Predicate = check => check.Tags.Contains(ReadinessTag),
        });

        return endpoints;
    }

    /// <summary>Tag applied to readiness-relevant health checks (database, RabbitMQ, Redis, REST destinations).</summary>
    public const string ReadinessTag = "ready";
}
