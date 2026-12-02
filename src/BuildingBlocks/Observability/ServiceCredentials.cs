using EventBooking.BuildingBlocks.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace EventBooking.BuildingBlocks.Observability;

/// <summary>
/// Binds the <c>ServiceCredentials</c> configuration section shared by every service (see
/// deploy/docker-compose.yml INTERNAL_SERVICE_CREDENTIAL). One shared dev-time secret is a proposed
/// default pending the "cookie session storage" / service-credential open question in
/// docs/implementation/16-open-questions-and-assumptions.md; production may move to per-pair credentials.
/// </summary>
public sealed class ServiceCredentialOptions
{
    public const string SectionName = "ServiceCredentials";

    /// <summary>The credential this service expects on inbound /api/internal/* requests, and sends on its own outbound internal calls.</summary>
    public string? Inbound { get; set; }

    /// <summary>Path prefix that requires the credential. The gateway never routes anything under this prefix.</summary>
    public string InternalPathPrefix { get; set; } = "/api/internal";
}

/// <summary>Outgoing handler for every internal REST client: attaches this service's shared credential.</summary>
public sealed class InternalServiceCredentialHandler(IOptions<ServiceCredentialOptions> options) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrEmpty(options.Value.Inbound))
        {
            request.Headers.Remove(CorrelationHeaders.ServiceCredential);
            request.Headers.Add(CorrelationHeaders.ServiceCredential, options.Value.Inbound);
        }

        return base.SendAsync(request, cancellationToken);
    }
}

/// <summary>
/// Rejects any request under <see cref="ServiceCredentialOptions.InternalPathPrefix"/> that does not carry
/// the configured credential. The gateway never routes these paths, so this is a second, independent
/// enforcement point inside each service (docs/implementation/04-shared-contracts-and-messaging.md).
/// </summary>
public sealed class ServiceCredentialValidationMiddleware(
    RequestDelegate next,
    IOptions<ServiceCredentialOptions> options,
    ICorrelationIdAccessor correlationIdAccessor)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var requiresCredential = context.Request.Path.StartsWithSegments(options.Value.InternalPathPrefix);
        if (!requiresCredential)
        {
            await next(context);
            return;
        }

        var provided = context.Request.Headers[CorrelationHeaders.ServiceCredential].ToString();
        var expected = options.Value.Inbound;

        if (string.IsNullOrEmpty(expected) || !string.Equals(provided, expected, StringComparison.Ordinal))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            context.Response.ContentType = "application/problem+json";
            var problem = new ProblemResponse(
                Type: "about:blank",
                Title: "Missing or invalid service credential",
                Status: StatusCodes.Status401Unauthorized,
                Code: "internal_service_credential_invalid",
                Detail: "This endpoint is for service-to-service calls only.",
                TraceId: context.TraceIdentifier,
                CorrelationId: correlationIdAccessor.CorrelationId);
            await context.Response.WriteAsJsonAsync(problem);
            return;
        }

        await next(context);
    }
}

public static class ServiceCredentialExtensions
{
    public static IServiceCollection AddInternalServiceCredentials(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<ServiceCredentialOptions>(configuration.GetSection(ServiceCredentialOptions.SectionName));
        services.AddTransient<InternalServiceCredentialHandler>();
        return services;
    }

    /// <summary>Must run after <see cref="ServiceObservabilityExtensions.UseServiceObservability"/> (needs the correlation ID) and before endpoint routing.</summary>
    public static IApplicationBuilder UseServiceCredentialValidation(this IApplicationBuilder app)
    {
        return app.UseMiddleware<ServiceCredentialValidationMiddleware>();
    }
}
