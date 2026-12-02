namespace EventBooking.BuildingBlocks.Contracts;

/// <summary>
/// RFC 7807-style problem response shared by every public and internal endpoint.
/// See docs/implementation/03-solution-structure-and-conventions.md "Error and API conventions".
/// </summary>
public sealed record ProblemResponse(
    string Type,
    string Title,
    int Status,
    string Code,
    string Detail,
    string TraceId,
    Guid CorrelationId);

/// <summary>Shared paginated list envelope used by public read endpoints (e.g. event listing).</summary>
public sealed record PagedResult<TItem>(
    IReadOnlyList<TItem> Items,
    int Page,
    int PageSize,
    long TotalCount);

/// <summary>
/// Header names agreed between the gateway, services and the notification pipeline.
/// </summary>
public static class CorrelationHeaders
{
    /// <summary>Carried on every public and internal HTTP request; generated at the gateway if absent.</summary>
    public const string CorrelationId = "X-Correlation-Id";

    /// <summary>Carried on every retryable command (reservation, payment, refund, notification publish).</summary>
    public const string IdempotencyKey = "Idempotency-Key";

    /// <summary>Service-to-service credential required on every internal /api/internal/* endpoint.</summary>
    public const string ServiceCredential = "X-Service-Credential";
}
