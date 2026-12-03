using EventBooking.BuildingBlocks.Contracts;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace EventBooking.BuildingBlocks.Observability;

/// <summary>
/// Reads the ambient correlation ID for the current request. Registered as scoped so Infrastructure
/// REST clients and notification publishers can attach it without taking a direct HttpContext dependency.
/// </summary>
public interface ICorrelationIdAccessor
{
    /// <summary>The correlation ID for the current request or background operation.</summary>
    Guid CorrelationId { get; }
}

/// <summary>Default accessor backed by <see cref="IHttpContextAccessor"/>, falling back to a new ID outside a request.</summary>
public sealed class HttpContextCorrelationIdAccessor(IHttpContextAccessor httpContextAccessor) : ICorrelationIdAccessor
{
    public Guid CorrelationId =>
        httpContextAccessor.HttpContext?.Items[CorrelationIdMiddleware.HttpContextItemKey] as Guid?
        ?? Guid.NewGuid();
}

/// <summary>
/// Accepts a valid incoming <see cref="CorrelationHeaders.CorrelationId"/> or generates one, stores it on
/// <see cref="HttpContext.Items"/> for the request, echoes it on the response, and pushes it into the
/// logger scope so every log line for the request is correlatable (NFR-23).
/// </summary>
public sealed class CorrelationIdMiddleware(RequestDelegate next, ILogger<CorrelationIdMiddleware> logger)
{
    public const string HttpContextItemKey = "CorrelationId";

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = ResolveIncoming(context) ?? Guid.NewGuid();
        context.Items[HttpContextItemKey] = correlationId;
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[CorrelationHeaders.CorrelationId] = correlationId.ToString();
            return Task.CompletedTask;
        });

        // A templated scope (not a bare Dictionary) is required: the console formatter writes a scope
        // via its ToString(), and Dictionary<string,object>'s default ToString() prints its type name,
        // not its contents (measured, H6 2026-12-03). The templated overload produces a FormattedLogValues
        // whose ToString() renders the substituted value.
        using (logger.BeginScope("CorrelationId:{CorrelationId}", correlationId))
        {
            await next(context);
        }
    }

    private static Guid? ResolveIncoming(HttpContext context)
    {
        if (context.Request.Headers.TryGetValue(CorrelationHeaders.CorrelationId, out var values)
            && Guid.TryParse(values.ToString(), out var parsed))
        {
            return parsed;
        }

        return null;
    }
}

/// <summary>
/// Outgoing <see cref="DelegatingHandler"/> for every internal REST client created through
/// <c>HttpClientFactory</c>: copies the ambient correlation ID onto the downstream request header.
/// </summary>
public sealed class CorrelationPropagationHandler(ICorrelationIdAccessor correlationIdAccessor) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        request.Headers.Remove(CorrelationHeaders.CorrelationId);
        request.Headers.Add(CorrelationHeaders.CorrelationId, correlationIdAccessor.CorrelationId.ToString());
        return base.SendAsync(request, cancellationToken);
    }
}
